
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
        _repository = repository;
        _statusService = statusService;
        _authorization = authorization;
        _dateTimeProvider = dateTimeProvider;
        _notificationPublisher = notificationPublisher;
    }

    public async Task ReviewApplicationAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        ApplicationStatus newStatus,
        string? remarks)
    {
        var application = await _repository.GetByIdAsync(applicationId);

        if (application == null)
            throw new InvalidOperationException("Application not found.");

        if (!_authorization.CanAccessApplication(
            application, employerCompanyId))
        {
            throw new UnauthorizedAccessException(
                "You cannot access this application.");
        }

        if (newStatus == ApplicationStatus.Withdrawn)
            throw new InvalidOperationException(
                "Employers cannot withdraw student applications.");

        var previousStatus = application.Status;

        if (!_statusService.IsValidTransition(
            previousStatus, newStatus))
        {
            throw new InvalidOperationException(
                $"Invalid status transition: {previousStatus} to {newStatus}.");
        }

        if (newStatus == ApplicationStatus.Selected)
            throw new InvalidOperationException(
                "Use the selection capacity workflow to select a candidate.");

        application.Status = newStatus;
        application.UpdatedAt = _dateTimeProvider.UtcNow;

        var history = new StatusHistory
        {
            ApplicationId = application.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Remarks = remarks,
            ChangedByUserId = changedByUserId,
            ChangedAt = _dateTimeProvider.UtcNow
        };

        await _repository.AddStatusHistoryAsync(history);
        await _repository.SaveChangesAsync();

        var notification = JsonSerializer.Serialize(new
        {
            ApplicationId = application.Id,
            PreviousStatus = previousStatus.ToString(),
            NewStatus = newStatus.ToString(),
            Message = $"Your application status changed to {newStatus}."
        });

        await _notificationPublisher.PublishAsync(notification);
    }
}
