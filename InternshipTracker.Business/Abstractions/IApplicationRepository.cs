using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Abstractions;

public interface IApplicationRepository
{
    Task<Application?> GetByIdAsync(int applicationId);

    Task<IEnumerable<Application>> GetByStudentIdAsync(int studentId);

    Task<IEnumerable<Application>> GetByInternshipIdAsync(int internshipId);

    Task<bool> ExistsAsync(int studentId, int internshipId);

    Task AddAsync(Application application);

    Task SaveChangesAsync();
    Task<Student?> GetStudentByIdAsync(int studentId);

    Task<Internship?> GetInternshipByIdAsync(int internshipId);

    Task AddStatusHistoryAsync(StatusHistory history);

    Task<bool> TrySelectApplicationAsync(
    int applicationId,
    int employerCompanyId,
    int changedByUserId,
    string? remarks,
    DateTime changedAt);

    Task AddSnapshotAsync(ApplicationSnapshot snapshot);
}