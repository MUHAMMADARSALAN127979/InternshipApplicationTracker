
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Abstractions;

public interface ICompanyRepository
{
    Task<Company?> GetByEmployerUserIdAsync(int userId);

    Task UpdateAsync(Company company);

    Task SaveChangesAsync();
}
