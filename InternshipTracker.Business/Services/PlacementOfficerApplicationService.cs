
using System.Text.Json;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class PlacementOfficerApplicationService
{
    private readonly IApplicationRepository _repository;
    private readonly ApplicationStatusService _statusService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly INotificationPublisher _notificationPublisher;

    public PlacementOfficerApplicationService(
        IApplicationRepository repository,
        ApplicationStatusService statusService,
        IDateTimeProvider dateTimeProvider,
        INotificationPublisher notificationPublisher)
    {
        _repository = repository;
        _statusService = statusService;
        _dateTimeProvider = dateTimeProvider;
        _notificationPublisher = notificationPublisher;
    }

    public async Task<IEnumerable<Application>> GetAllApplicationsAsync()
    {
        return await _repository.GetAllAsync();
    }

    public async Task UpdateApplicationStatusAsync(
        int applicationId,
        int changedByUserId,
        ApplicationStatus newStatus,
        string? remarks)
    {
        var application = await _repository.GetByIdAsync(applicationId);

        if (application == null)
            throw new InvalidOperationException("Application not found.");

        if (newStatus == ApplicationStatus.Selected ||
            newStatus == ApplicationStatus.Withdrawn ||
            newStatus == ApplicationStatus.InterviewScheduled)
        {
            throw new InvalidOperationException(
                "This status must be handled through its dedicated workflow.");
        }

        var previousStatus = application.Status;

        if (!_statusService.IsValidTransition(previousStatus, newStatus))
        {
            throw new InvalidOperationException(
                $"Invalid status transition: {previousStatus} to {newStatus}.");
        }

        var changedAt = _dateTimeProvider.UtcNow;

        application.Status = newStatus;
        application.UpdatedAt = changedAt;

        var history = new StatusHistory
        {
            ApplicationId = application.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Remarks = remarks,
            ChangedByUserId = changedByUserId,
            ChangedAt = changedAt
        };

        await _repository.AddStatusHistoryAsync(history);
        await _repository.SaveChangesAsync();

        await PublishStatusNotificationAsync(
            application,
            previousStatus,
            newStatus);
    }

    public async Task SelectApplicationAsync(
        int applicationId,
        int changedByUserId,
        string? remarks)
    {
        var application = await _repository.GetByIdAsync(applicationId);

        if (application == null)
            throw new InvalidOperationException("Application not found.");

        var previousStatus = application.Status;

        bool selected =
            await _repository.TrySelectApplicationAsPlacementOfficerAsync(
                applicationId,
                changedByUserId,
                remarks,
                _dateTimeProvider.UtcNow);

        if (!selected)
        {
            throw new InvalidOperationException(
                "Selection failed. The application must have an interview scheduled and the internship must have available positions.");
        }

        await PublishStatusNotificationAsync(
            application,
            previousStatus,
            ApplicationStatus.Selected);
    }

    private async Task PublishStatusNotificationAsync(
        Application application,
        ApplicationStatus previousStatus,
        ApplicationStatus newStatus)
    {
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
