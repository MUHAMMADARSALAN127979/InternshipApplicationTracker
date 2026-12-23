
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Data.Repositories;

public class ApplicationRepository : IApplicationRepository
{
    private readonly ApplicationDbContext _context;

    public ApplicationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Application?> GetByIdAsync(int applicationId)
    {
        return await _context.Applications
            .Include(a => a.Internship)
                .ThenInclude(i => i.Company)
            .Include(a => a.Student)
                .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(a => a.Id == applicationId);
    }

    public async Task<IEnumerable<Application>> GetAllAsync()
    {
        return await _context.Applications
            .AsNoTracking()
            .Include(a => a.Internship)
                .ThenInclude(i => i.Company)
            .Include(a => a.Student)
                .ThenInclude(s => s.User)
            .OrderByDescending(a => a.AppliedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Application>> GetByStudentIdAsync(
        int studentId)
    {
        return await _context.Applications
            .AsNoTracking()
            .Include(a => a.Internship)
                .ThenInclude(i => i.Company)
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.AppliedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Application>> GetByInternshipIdAsync(
        int internshipId)
    {
        return await _context.Applications
            .Include(a => a.Student)
                .ThenInclude(s => s.User)
            .Where(a => a.InternshipId == internshipId)
            .ToListAsync();
    }

    public async Task<IEnumerable<Application>> GetByEmployerUserIdAsync(
        int userId)
    {
        return await _context.Applications
            .AsNoTracking()
            .Include(a => a.Student)
                .ThenInclude(s => s.User)
            .Include(a => a.Internship)
            .Where(a => a.Internship.Company.Employers
                .Any(e => e.UserId == userId))
            .OrderByDescending(a => a.AppliedAt)
            .ToListAsync();
    }

    public async Task<bool> ExistsAsync(int studentId, int internshipId)
    {
        return await _context.Applications
            .AnyAsync(a =>
                a.StudentId == studentId &&
                a.InternshipId == internshipId);
    }

    public async Task AddAsync(Application application)
    {
        await _context.Applications.AddAsync(application);
    }

    public async Task SaveChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.GetBaseException() is
                  Microsoft.Data.SqlClient.SqlException sqlException
                  && (sqlException.Number == 2601 ||
                      sqlException.Number == 2627))
        {
            throw new InvalidOperationException(
                "You have already applied for this internship.",
                ex);
        }
    }

    public async Task<Student?> GetStudentByIdAsync(int studentId)
    {
        return await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == studentId);
    }

    public async Task<Student?> GetStudentByUserIdAsync(int userId)
    {
        return await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);
    }

    public async Task UpdateStudentAsync(Student student)
    {
        _context.Students.Update(student);

        await _context.SaveChangesAsync();
    }

    public async Task<Internship?> GetInternshipByIdAsync(int internshipId)
    {
        return await _context.Internships
            .FirstOrDefaultAsync(i => i.Id == internshipId);
    }

    public async Task AddStatusHistoryAsync(StatusHistory history)
    {
        await _context.StatusHistories.AddAsync(history);
    }

    // =========================================================
    // Employer candidate selection
    // =========================================================

    public async Task<bool> TrySelectApplicationAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        string? remarks,
        DateTime changedAt)
    {
        return await TrySelectApplicationInternalAsync(
            applicationId,
            changedByUserId,
            remarks,
            changedAt,
            employerCompanyId);
    }

    // =========================================================
    // Placement Officer candidate selection
    // =========================================================

    public async Task<bool> TrySelectApplicationAsPlacementOfficerAsync(
        int applicationId,
        int changedByUserId,
        string? remarks,
        DateTime changedAt)
    {
        return await TrySelectApplicationInternalAsync(
            applicationId,
            changedByUserId,
            remarks,
            changedAt,
            null);
    }

    // =========================================================
    // Shared selection workflow
    // =========================================================

    private async Task<bool> TrySelectApplicationInternalAsync(
        int applicationId,
        int changedByUserId,
        string? remarks,
        DateTime changedAt,
        int? employerCompanyId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        var internshipId = await _context.Applications
            .AsNoTracking()
            .Where(a => a.Id == applicationId)
            .Select(a => (int?)a.InternshipId)
            .FirstOrDefaultAsync();

        if (internshipId == null)
            return false;

        // Lock internship row during selection.
        var internship = await _context.Internships
            .FromSqlInterpolated($@"
                SELECT * FROM [Internships]
                WITH (UPDLOCK, HOLDLOCK)
                WHERE [Id] = {internshipId.Value}")
            .FirstOrDefaultAsync();

        if (internship == null)
            return false;

        var application = await _context.Applications
            .FirstOrDefaultAsync(a => a.Id == applicationId);

        if (application == null)
            return false;

        // Verify employer ownership.
        if (employerCompanyId.HasValue &&
            internship.CompanyId != employerCompanyId.Value)
        {
            return false;
        }

        // Only interviewed candidates can be selected.
        if (application.Status != ApplicationStatus.InterviewScheduled)
            return false;

        // Check remaining positions.
        if (internship.AvailablePositions <= 0)
            return false;

        var previousStatus = application.Status;

        // Decrease remaining positions.
        internship.AvailablePositions--;

        // Update application status.
        application.Status = ApplicationStatus.Selected;
        application.UpdatedAt = changedAt;

        // Record status history.
        var history = new StatusHistory
        {
            ApplicationId = application.Id,
            PreviousStatus = previousStatus,
            NewStatus = ApplicationStatus.Selected,
            Remarks = remarks,
            ChangedByUserId = changedByUserId,
            ChangedAt = changedAt
        };

        await _context.StatusHistories.AddAsync(history);

        // Save both changes together.
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return true;
    }

    public async Task AddSnapshotAsync(ApplicationSnapshot snapshot)
    {
        await _context.ApplicationSnapshots.AddAsync(snapshot);
    }
}
