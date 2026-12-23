
using System.Text.Json;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class EmployerApplicationService
{
    private readonly IApplicationRepository _applicationRepository;
    private readonly ApplicationReviewService _applicationReviewService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly INotificationPublisher _notificationPublisher;

    public EmployerApplicationService(
        IApplicationRepository applicationRepository,
        ApplicationReviewService applicationReviewService,
        IDateTimeProvider dateTimeProvider,
        INotificationPublisher notificationPublisher)
    {
        _applicationRepository = applicationRepository;
        _applicationReviewService = applicationReviewService;
        _dateTimeProvider = dateTimeProvider;
        _notificationPublisher = notificationPublisher;
    }

    public async Task<IEnumerable<Application>> GetMyApplicationsAsync(int userId)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid employer user ID.");

        return await _applicationRepository.GetByEmployerUserIdAsync(userId);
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

        await _applicationReviewService.ReviewApplicationAsync(
            applicationId,
            employerCompanyId,
            changedByUserId,
            newStatus,
            remarks);
    }

    public async Task SelectCandidateAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        string? remarks)
    {
        if (applicationId <= 0)
            throw new ArgumentException("Invalid application ID.");

        if (employerCompanyId <= 0)
            throw new ArgumentException("Invalid employer company ID.");

        if (changedByUserId <= 0)
            throw new ArgumentException("Invalid employer user ID.");

        var application =
            await _applicationRepository.GetByIdAsync(applicationId);

        if (application == null)
            throw new InvalidOperationException("Application not found.");

        if (application.Internship == null ||
            application.Internship.CompanyId != employerCompanyId)
        {
            throw new UnauthorizedAccessException(
                "You cannot select a candidate for another company's internship.");
        }

        var previousStatus = application.Status;

        bool selected =
            await _applicationRepository.TrySelectApplicationAsync(
                applicationId,
                employerCompanyId,
                changedByUserId,
                remarks,
                _dateTimeProvider.UtcNow);

        if (!selected)
        {
            throw new InvalidOperationException(
                "Selection failed. The application must have an interview scheduled and the internship must have available positions.");
        }

        var notification = JsonSerializer.Serialize(new
        {
            UserId = application.Student.UserId,
            ApplicationId = applicationId,
            PreviousStatus = previousStatus.ToString(),
            NewStatus = ApplicationStatus.Selected.ToString(),
            Message = "Your application status changed to Selected."
        });

        await _notificationPublisher.PublishAsync(notification);
    }
}
