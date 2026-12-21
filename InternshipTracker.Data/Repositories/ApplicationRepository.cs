using Microsoft.EntityFrameworkCore;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;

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

    public async Task<IEnumerable<Application>> GetByStudentIdAsync(
        int studentId)
    {
        return await _context.Applications
            .Include(a => a.Internship)
            .Where(a => a.StudentId == studentId)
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

    public async Task<Internship?> GetInternshipByIdAsync(int internshipId)
    {
        return await _context.Internships
            .FirstOrDefaultAsync(i => i.Id == internshipId);
    }
    public async Task AddStatusHistoryAsync(StatusHistory history)
    {
        await _context.StatusHistories.AddAsync(history);
    }


    public async Task<bool> TrySelectApplicationAsync(
        int applicationId,
        int employerCompanyId,
        int changedByUserId,
        string? remarks,
        DateTime changedAt)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        // Find the internship associated with this application.
        var internshipId = await _context.Applications
            .AsNoTracking()
            .Where(a => a.Id == applicationId)
            .Select(a => (int?)a.InternshipId)
            .FirstOrDefaultAsync();

        if (internshipId == null)
            return false;

        // Lock the internship row to serialize selection requests.
        var internship = await _context.Internships
            .FromSqlInterpolated($@"
            SELECT * FROM [Internships]
            WITH (UPDLOCK, HOLDLOCK)
            WHERE [Id] = {internshipId.Value}")
            .FirstOrDefaultAsync();

        if (internship == null)
            return false;

        var application = await _context.Applications
            .Include(a => a.Internship)
            .FirstOrDefaultAsync(a => a.Id == applicationId);

        if (application == null)
            return false;

        // Verify employer company ownership.
        if (application.Internship.CompanyId != employerCompanyId)
            return false;

        // Only interview-scheduled applications can be selected.
        if (application.Status !=
            InternshipTracker.Domain.Enums.ApplicationStatus.InterviewScheduled)
            return false;

        // Count already selected candidates.
        int selectedCount = await _context.Applications
            .CountAsync(a =>
                a.InternshipId == internshipId.Value &&
                a.Status ==
                    InternshipTracker.Domain.Enums.ApplicationStatus.Selected);

        if (selectedCount >= internship.AvailablePositions)
            return false;

        var previousStatus = application.Status;

        application.Status =
            InternshipTracker.Domain.Enums.ApplicationStatus.Selected;

        application.UpdatedAt = changedAt;

        var history = new StatusHistory
        {
            ApplicationId = application.Id,
            PreviousStatus = previousStatus,
            NewStatus =
                InternshipTracker.Domain.Enums.ApplicationStatus.Selected,
            Remarks = remarks,
            ChangedByUserId = changedByUserId,
            ChangedAt = changedAt
        };

        await _context.StatusHistories.AddAsync(history);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }

    public async Task AddSnapshotAsync(ApplicationSnapshot snapshot)
    {
        await _context.ApplicationSnapshots.AddAsync(snapshot);
    }


}