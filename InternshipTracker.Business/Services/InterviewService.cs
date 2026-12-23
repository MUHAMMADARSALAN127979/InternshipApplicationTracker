
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class InterviewService
{
    private readonly IInterviewRepository _repository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public InterviewService(
        IInterviewRepository repository,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IEnumerable<Application>>
        GetShortlistedApplicationsAsync()
    {
        return await _repository.GetShortlistedApplicationsAsync();
    }

    public async Task ScheduleInterviewAsync(
        int applicationId,
        int changedByUserId,
        DateTime scheduledAt,
        string location,
        string? notes)
    {
        if (scheduledAt <= _dateTimeProvider.UtcNow)
        {
            throw new InvalidOperationException(
                "Interview date and time must be in the future.");
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            throw new InvalidOperationException(
                "Please enter the interview location or meeting details.");
        }

        bool scheduled = await _repository.ScheduleInterviewAsync(
            applicationId,
            changedByUserId,
            scheduledAt,
            location.Trim(),
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            _dateTimeProvider.UtcNow);

        if (!scheduled)
        {
            throw new InvalidOperationException(
                "Interview could not be scheduled. The application may no longer be shortlisted or an interview may already exist.");
        }
    }
}
