
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class EmployerInternshipService
{
    private readonly IInternshipRepository _internshipRepository;

    public EmployerInternshipService(
        IInternshipRepository internshipRepository)
    {
        _internshipRepository = internshipRepository;
    }

    public async Task<IEnumerable<Internship>> GetMyInternshipsAsync(
        int userId)
    {
        ValidateUserId(userId);

        return await _internshipRepository
            .GetByEmployerUserIdAsync(userId);
    }

    public async Task CreateInternshipAsync(
        int userId,
        string title,
        string description,
        string requiredSkills,
        int availablePositions,
        DateTime closingDate)
    {
        ValidateUserId(userId);

        ValidateInternshipDetails(
            title,
            description,
            requiredSkills,
            availablePositions,
            closingDate);

        int? companyId =
            await _internshipRepository
                .GetCompanyIdByEmployerUserIdAsync(userId);

        if (companyId == null)
            throw new InvalidOperationException(
                "Your employer account is not linked to a company.");

        var internship = new Internship
        {
            CompanyId = companyId.Value,
            Title = title.Trim(),
            Description = description.Trim(),
            RequiredSkills = requiredSkills.Trim(),
            AvailablePositions = availablePositions,
            ClosingDate = closingDate,
            IsApproved = false,
            IsActive = true
        };

        await _internshipRepository.AddAsync(internship);
        await _internshipRepository.SaveChangesAsync();
    }

    public async Task UpdateInternshipAsync(
        int userId,
        int internshipId,
        string title,
        string description,
        string requiredSkills,
        int availablePositions,
        DateTime closingDate)
    {
        ValidateUserId(userId);

        if (internshipId <= 0)
            throw new InvalidOperationException(
                "Invalid internship.");

        ValidateInternshipDetails(
            title,
            description,
            requiredSkills,
            availablePositions,
            closingDate);

        var internship =
            await _internshipRepository.GetByIdForEmployerAsync(
                internshipId,
                userId);

        if (internship == null)
            throw new InvalidOperationException(
                "Internship not found or you do not have permission to edit it.");

        internship.Title = title.Trim();
        internship.Description = description.Trim();
        internship.RequiredSkills = requiredSkills.Trim();
        internship.AvailablePositions = availablePositions;
        internship.ClosingDate = closingDate;

        // Changes require Placement Officer re-approval.
        internship.IsApproved = false;

        await _internshipRepository.UpdateAsync(internship);
        await _internshipRepository.SaveChangesAsync();
    }

    public async Task DeleteInternshipAsync(
        int userId,
        int internshipId)
    {
        ValidateUserId(userId);

        if (internshipId <= 0)
            throw new InvalidOperationException(
                "Invalid internship.");

        var internship =
            await _internshipRepository.GetByIdForEmployerAsync(
                internshipId,
                userId);

        if (internship == null)
            throw new InvalidOperationException(
                "Internship not found or you do not have permission to delete it.");

        await _internshipRepository.DeleteAsync(internship);
        await _internshipRepository.SaveChangesAsync();
    }

    private static void ValidateUserId(int userId)
    {
        if (userId <= 0)
            throw new InvalidOperationException(
                "Invalid employer account.");
    }

    private static void ValidateInternshipDetails(
        string title,
        string description,
        string requiredSkills,
        int availablePositions,
        DateTime closingDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidOperationException(
                "Internship title is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new InvalidOperationException(
                "Internship description is required.");

        if (string.IsNullOrWhiteSpace(requiredSkills))
            throw new InvalidOperationException(
                "Required skills are required.");

        if (availablePositions <= 0)
            throw new InvalidOperationException(
                "Available positions must be greater than zero.");

        if (closingDate.Date < DateTime.Today)
            throw new InvalidOperationException(
                "Closing date cannot be in the past.");
    }
}
