
using System.Text.Json;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class SelectionCapacityService
{
    private readonly IApplicationRepository _repository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly INotificationPublisher _notificationPublisher;

    public SelectionCapacityService(
        IApplicationRepository repository,
        IDateTimeProvider dateTimeProvider,
        INotificationPublisher notificationPublisher)
    {
        _repository = repository;
        _dateTimeProvider = dateTimeProvider;
        _notificationPublisher = notificationPublisher;
    }

    public bool HasAvailableCapacity(
        Internship internship,
        IEnumerable<Application> applications)
    {
        if (internship.AvailablePositions <= 0)
            return false;

        int selectedCount = applications.Count(a =>
            a.InternshipId == internship.Id &&
            a.Status == ApplicationStatus.Selected);

        return selectedCount < internship.AvailablePositions;
    }

    public async Task SelectApplicationAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        string? remarks)
    {
        var application = await _repository.GetByIdAsync(applicationId);

        if (application == null)
        {
            throw new InvalidOperationException(
                "Application not found.");
        }

        var previousStatus = application.Status;

        bool selected =
            await _repository.TrySelectApplicationAsync(
                applicationId,
                employerCompanyId,
                changedByUserId,
                remarks,
                _dateTimeProvider.UtcNow);

        if (!selected)
        {
            throw new InvalidOperationException(
                "Selection failed. Check authorization, application status, and available positions.");
        }

        var notification = JsonSerializer.Serialize(new
        {
            UserId = application.Student.UserId,
            ApplicationId = applicationId,
            PreviousStatus = previousStatus.ToString(),
            NewStatus = ApplicationStatus.Selected.ToString(),
            Message = "Congratulations! Your application has been selected."
        });

        await _notificationPublisher.PublishAsync(notification);
    }
}
