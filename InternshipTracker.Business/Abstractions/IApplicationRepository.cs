
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Abstractions;

public interface IApplicationRepository
{
    Task<Application?> GetByIdAsync(int applicationId);

    // Placement Officer: retrieve all applications.
    Task<IEnumerable<Application>> GetAllAsync();

    // Student: retrieve their applications.
    Task<IEnumerable<Application>> GetByStudentIdAsync(int studentId);

    // Retrieve applications for a specific internship.
    Task<IEnumerable<Application>> GetByInternshipIdAsync(int internshipId);

    // Employer: retrieve applications for their company's internships.
    Task<IEnumerable<Application>> GetByEmployerUserIdAsync(int userId);

    Task<bool> ExistsAsync(int studentId, int internshipId);

    Task AddAsync(Application application);

    Task SaveChangesAsync();

    // Retrieve student by Student ID.
    Task<Student?> GetStudentByIdAsync(int studentId);

    // Retrieve student by logged-in User ID.
    Task<Student?> GetStudentByUserIdAsync(int userId);

    // Update student profile information.
    Task UpdateStudentAsync(Student student);

    Task<Internship?> GetInternshipByIdAsync(int internshipId);

    Task AddStatusHistoryAsync(StatusHistory history);

    // Employer candidate selection.
    Task<bool> TrySelectApplicationAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        string? remarks,
        DateTime changedAt);

    // Placement Officer candidate selection.
    Task<bool> TrySelectApplicationAsPlacementOfficerAsync(
        int applicationId,
        int changedByUserId,
        string? remarks,
        DateTime changedAt);

    Task AddSnapshotAsync(ApplicationSnapshot snapshot);
}
