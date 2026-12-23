
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Abstractions;

public interface IInterviewRepository
{
    Task<IEnumerable<Application>> GetShortlistedApplicationsAsync();

    Task<bool> ScheduleInterviewAsync(
        int applicationId,
        int changedByUserId,
        DateTime scheduledAt,
        string location,
        string? notes,
        DateTime changedAt);
}
