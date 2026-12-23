
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class RegistrationService
{
    private readonly IUserRepository _userRepository;

    public RegistrationService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task RegisterStudentAsync(
        string fullName,
        string email,
        string password,
        string studentNumber,
        string degreeProgram,
        string phoneNumber)
    {
        ValidateCommonDetails(fullName, email, password);

        if (string.IsNullOrWhiteSpace(studentNumber))
            throw new ArgumentException("Student number is required.");

        if (string.IsNullOrWhiteSpace(degreeProgram))
            throw new ArgumentException("Degree program is required.");

        email = email.Trim().ToLowerInvariant();

        await EnsureEmailAvailableAsync(email);

        var (hash, salt) = AuthenticationService.HashPassword(password);

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = email,
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = UserRole.Student,
            IsActive = true
        };

        var student = new Student
        {
            User = user,
            StudentNumber = studentNumber.Trim(),
            DegreeProgram = degreeProgram.Trim(),
            PhoneNumber = phoneNumber.Trim()
        };

        user.StudentProfile = student;

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();
    }

    public async Task RegisterEmployerAsync(
        string fullName,
        string email,
        string password,
        string companyName,
        string companyDescription,
        string companyAddress,
        string jobTitle)
    {
        ValidateCommonDetails(fullName, email, password);

        if (string.IsNullOrWhiteSpace(companyName))
            throw new ArgumentException("Company name is required.");

        if (string.IsNullOrWhiteSpace(companyDescription))
            throw new ArgumentException("Company description is required.");

        if (string.IsNullOrWhiteSpace(companyAddress))
            throw new ArgumentException("Company address is required.");

        if (string.IsNullOrWhiteSpace(jobTitle))
            throw new ArgumentException("Job title is required.");

        email = email.Trim().ToLowerInvariant();

        await EnsureEmailAvailableAsync(email);

        var (hash, salt) = AuthenticationService.HashPassword(password);

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = email,
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = UserRole.Employer,
            IsActive = true
        };

        var company = new Company
        {
            CompanyName = companyName.Trim(),
            Description = companyDescription.Trim(),
            Address = companyAddress.Trim(),
            ContactEmail = email,
            IsApproved = false
        };

        var employer = new Employer
        {
            User = user,
            Company = company,
            JobTitle = jobTitle.Trim()
        };

        user.EmployerProfile = employer;

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();
    }

    private async Task EnsureEmailAvailableAsync(string email)
    {
        var existingUser = await _userRepository.GetByEmailAsync(email);

        if (existingUser != null)
            throw new InvalidOperationException(
                "An account with this email address already exists.");
    }

    private static void ValidateCommonDetails(
        string fullName,
        string email,
        string password)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email address is required.");

        if (!email.Contains('@') || !email.Contains('.'))
            throw new ArgumentException("Please enter a valid email address.");

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new ArgumentException(
                "Password must contain at least 8 characters.");
    }
}
