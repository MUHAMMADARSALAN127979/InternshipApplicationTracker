
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InternshipTracker.Data.Repositories;

public class CompanyRepository : ICompanyRepository
{
    private readonly ApplicationDbContext _context;

    public CompanyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Company?> GetByEmployerUserIdAsync(int userId)
    {
        return await _context.Employers
            .Where(e => e.UserId == userId)
            .Select(e => e.Company)
            .FirstOrDefaultAsync();
    }

    public async Task UpdateAsync(Company company)
    {
        _context.Companies.Update(company);
        await Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
