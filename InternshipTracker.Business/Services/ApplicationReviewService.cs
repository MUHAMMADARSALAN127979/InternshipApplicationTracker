
using System;
using System.Text.Json;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class ApplicationReviewService
{
    private readonly IApplicationRepository _repository;
    private readonly ApplicationStatusService _statusService;
    private readonly EmployerAuthorizationService _authorization;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly INotificationPublisher _notificationPublisher;

    public ApplicationReviewService(
        IApplicationRepository repository,
        ApplicationStatusService statusService,
        EmployerAuthorizationService authorization,
        IDateTimeProvider dateTimeProvider,
        INotificationPublisher notificationPublisher)
    {
        _repository = repository ??
            throw new ArgumentNullException(nameof(repository));

        _statusService = statusService ??
            throw new ArgumentNullException(nameof(statusService));

        _authorization = authorization ??
            throw new ArgumentNullException(nameof(authorization));

        _dateTimeProvider = dateTimeProvider ??
            throw new ArgumentNullException(nameof(dateTimeProvider));

        _notificationPublisher = notificationPublisher ??
            throw new ArgumentNullException(nameof(notificationPublisher));
    }

    public async Task ReviewApplicationAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        ApplicationStatus newStatus,
        string? remarks)
    {
        if (applicationId <= 0)
            throw new ArgumentException("Invalid application ID.");

        if (employerCompanyId <= 0)
            throw new ArgumentException("Invalid employer company ID.");

        if (changedByUserId <= 0)
            throw new ArgumentException("Invalid employer user ID.");

        var application =
            await _repository.GetByIdAsync(applicationId);

        if (application == null)
        {
            throw new InvalidOperationException(
                "Application not found.");
        }

        if (!_authorization.CanAccessApplication(
            application,
            employerCompanyId))
        {
            throw new UnauthorizedAccessException(
                "You cannot access this application.");
        }

        if (newStatus == ApplicationStatus.Withdrawn)
        {
            throw new InvalidOperationException(
                "Employers cannot withdraw student applications.");
        }

        if (newStatus == ApplicationStatus.Selected)
        {
            throw new InvalidOperationException(
                "Use the selection capacity workflow to select a candidate.");
        }

        var previousStatus = application.Status;

        if (!_statusService.IsValidTransition(
            previousStatus,
            newStatus))
        {
            throw new InvalidOperationException(
                $"Invalid status transition: {previousStatus} to {newStatus}.");
        }

        var currentTime = _dateTimeProvider.UtcNow;

        application.Status = newStatus;
        application.UpdatedAt = currentTime;

        var history = new StatusHistory
        {
            ApplicationId = application.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Remarks = remarks,
            ChangedByUserId = changedByUserId,
            ChangedAt = currentTime
        };

        await _repository.AddStatusHistoryAsync(history);
        await _repository.SaveChangesAsync();

        var notification = JsonSerializer.Serialize(new
        {
            UserId = application.Student.UserId,
            ApplicationId = application.Id,
            PreviousStatus = previousStatus.ToString(),
            NewStatus = newStatus.ToString(),
            Message = $"Your application status changed to {newStatus}."
        });

        await _notificationPublisher.PublishAsync(notification);
    }
}
