
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace InternshipTracker.Data.Repositories;

public class InternshipRepository : IInternshipRepository
{
    private readonly ApplicationDbContext _context;

    public InternshipRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int?> GetCompanyIdByEmployerUserIdAsync(
        int userId)
    {
        return await _context.Employers
            .Where(e => e.UserId == userId)
            .Select(e => (int?)e.CompanyId)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Internship>> GetByEmployerUserIdAsync(
        int userId)
    {
        return await _context.Internships
            .Where(i => i.Company.Employers
                .Any(e => e.UserId == userId))
            .OrderByDescending(i => i.Id)
            .ToListAsync();
    }

    public async Task<Internship?> GetByIdForEmployerAsync(
        int internshipId,
        int userId)
    {
        return await _context.Internships
            .FirstOrDefaultAsync(i =>
                i.Id == internshipId &&
                i.Company.Employers.Any(e => e.UserId == userId));
    }

    public async Task<IEnumerable<Internship>> GetAvailableInternshipsAsync(
        DateTime currentDate)
    {
        Debug.WriteLine("========================================");
        Debug.WriteLine("STUDENT AVAILABLE INTERNSHIPS DIAGNOSTIC");
        Debug.WriteLine("========================================");

        var connection = _context.Database.GetDbConnection();

        Debug.WriteLine($"Database: {connection.Database}");
        Debug.WriteLine($"Server: {connection.DataSource}");
        Debug.WriteLine($"Current query date: {currentDate:O}");

        // Load all internships before applying filters.
        var allInternships = await _context.Internships
            .Include(i => i.Company)
            .OrderBy(i => i.Id)
            .ToListAsync();

        Debug.WriteLine(
            $"Total internships found: {allInternships.Count}");

        foreach (var internship in allInternships)
        {
            Debug.WriteLine(
                $"ID: {internship.Id} | " +
                $"Title: {internship.Title} | " +
                $"Approved: {internship.IsApproved} | " +
                $"Active: {internship.IsActive} | " +
                $"Closing Date: {internship.ClosingDate:O} | " +
                $"Company: {internship.Company?.CompanyName ?? "Unknown"}");
        }

        // Apply the original availability conditions.
        var availableInternships = allInternships
            .Where(i =>
                i.IsApproved &&
                i.IsActive &&
                i.ClosingDate > currentDate)
            .OrderBy(i => i.ClosingDate)
            .ToList();

        Debug.WriteLine("----------------------------------------");
        Debug.WriteLine(
            $"Available internships returned: {availableInternships.Count}");
        Debug.WriteLine("----------------------------------------");

        foreach (var internship in availableInternships)
        {
            Debug.WriteLine(
                $"AVAILABLE: ID {internship.Id} - {internship.Title}");
        }

        Debug.WriteLine("========================================");

        return availableInternships;
    }

    public async Task AddAsync(Internship internship)
    {
        await _context.Internships.AddAsync(internship);
    }

    public Task UpdateAsync(Internship internship)
    {
        _context.Internships.Update(internship);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Internship internship)
    {
        _context.Internships.Remove(internship);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
