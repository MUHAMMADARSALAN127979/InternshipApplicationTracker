
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Abstractions;

public interface IInternshipRepository
{
    Task<int?> GetCompanyIdByEmployerUserIdAsync(int userId);

    Task<IEnumerable<Internship>> GetByEmployerUserIdAsync(int userId);

    Task<Internship?> GetByIdForEmployerAsync(
        int internshipId,
        int userId);

    // Student: retrieve internships available for applications.
    Task<IEnumerable<Internship>> GetAvailableInternshipsAsync(
        DateTime currentDate);

    Task AddAsync(Internship internship);

    Task UpdateAsync(Internship internship);

    Task DeleteAsync(Internship internship);

    Task SaveChangesAsync();
}
