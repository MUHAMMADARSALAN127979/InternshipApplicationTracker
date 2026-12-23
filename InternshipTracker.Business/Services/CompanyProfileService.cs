
using System.Net.Mail;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class CompanyProfileService
{
    private readonly ICompanyRepository _companyRepository;

    public CompanyProfileService(ICompanyRepository companyRepository)
    {
        _companyRepository = companyRepository;
    }

    public async Task<Company?> GetCompanyProfileAsync(int userId)
    {
        if (userId <= 0)
            throw new InvalidOperationException("Invalid employer account.");

        return await _companyRepository.GetByEmployerUserIdAsync(userId);
    }

    public async Task UpdateCompanyProfileAsync(
        int userId,
        string companyName,
        string description,
        string address,
        string contactEmail)
    {
        if (userId <= 0)
            throw new InvalidOperationException("Invalid employer account.");

        if (string.IsNullOrWhiteSpace(companyName))
            throw new InvalidOperationException("Company name is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new InvalidOperationException("Company description is required.");

        if (string.IsNullOrWhiteSpace(address))
            throw new InvalidOperationException("Company address is required.");

        if (string.IsNullOrWhiteSpace(contactEmail))
            throw new InvalidOperationException("Contact email is required.");

        try
        {
            _ = new MailAddress(contactEmail.Trim());
        }
        catch
        {
            throw new InvalidOperationException("Please enter a valid contact email.");
        }

        var company = await _companyRepository.GetByEmployerUserIdAsync(userId);

        if (company == null)
            throw new InvalidOperationException("Company profile not found.");

        company.CompanyName = companyName.Trim();
        company.Description = description.Trim();
        company.Address = address.Trim();
        company.ContactEmail = contactEmail.Trim();

        // IsApproved is intentionally not modified.

        await _companyRepository.UpdateAsync(company);
        await _companyRepository.SaveChangesAsync();
    }
}
