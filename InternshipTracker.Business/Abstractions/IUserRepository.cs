
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);

    Task AddAsync(User user);

    Task SaveChangesAsync();
}
