
using Microsoft.EntityFrameworkCore;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Data.Repositories;

public class InterviewRepository : IInterviewRepository
{
    private readonly ApplicationDbContext _context;

    public InterviewRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Application>>
        GetShortlistedApplicationsAsync()
    {
        return await _context.Applications
            .AsNoTracking()
            .Include(a => a.Student)
                .ThenInclude(s => s.User)
            .Include(a => a.Internship)
                .ThenInclude(i => i.Company)
            .Where(a => a.Status == ApplicationStatus.Shortlisted)
            .OrderBy(a => a.AppliedAt)
            .ToListAsync();
    }

    public async Task<bool> ScheduleInterviewAsync(
        int applicationId,
        int changedByUserId,
        DateTime scheduledAt,
        string location,
        string? notes,
        DateTime changedAt)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        var application = await _context.Applications
            .FirstOrDefaultAsync(a => a.Id == applicationId);

        if (application == null)
            return false;

        if (application.Status != ApplicationStatus.Shortlisted)
            return false;

        bool alreadyScheduled = await _context.Interviews
            .AnyAsync(i => i.ApplicationId == applicationId);

        if (alreadyScheduled)
            return false;

        var interview = new Interview
        {
            ApplicationId = applicationId,
            ScheduledAt = scheduledAt,
            Location = location,
            Notes = notes
        };

        var history = new StatusHistory
        {
            ApplicationId = applicationId,
            PreviousStatus = application.Status,
            NewStatus = ApplicationStatus.InterviewScheduled,
            Remarks = "Interview scheduled. " + (notes ?? string.Empty),
            ChangedByUserId = changedByUserId,
            ChangedAt = changedAt
        };

        application.Status = ApplicationStatus.InterviewScheduled;
        application.UpdatedAt = changedAt;

        await _context.Interviews.AddAsync(interview);
        await _context.StatusHistories.AddAsync(history);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }
}
