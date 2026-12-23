
using InternshipTracker.Business.Services;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InternshipTracker.Data.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await context.Database.MigrateAsync();

        // 1. Seed Placement Officer
        bool officerExists = await context.Users
            .AnyAsync(u => u.Role == UserRole.PlacementOfficer);

        if (!officerExists)
        {
            string temporaryPassword =
                Environment.GetEnvironmentVariable(
                    "INTERNSHIP_OFFICER_PASSWORD")
                ?? throw new InvalidOperationException(
                    "Set the INTERNSHIP_OFFICER_PASSWORD environment variable.");

            var passwordData =
                AuthenticationService.HashPassword(temporaryPassword);

            var officer = new User
            {
                FullName = "Placement Officer",
                Email = "officer@internshiptracker.local",
                PasswordHash = passwordData.Hash,
                PasswordSalt = passwordData.Salt,
                Role = UserRole.PlacementOfficer,
                IsActive = true
            };

            await context.Users.AddAsync(officer);
            await context.SaveChangesAsync();
        }

        // 2. Seed Test Employer
        const string employerEmail = "employer@test.com";

        bool employerExists = await context.Users
            .AnyAsync(u => u.Email == employerEmail);

        if (!employerExists)
        {
            const string employerPassword = "Employer@123";

            var passwordData =
                AuthenticationService.HashPassword(employerPassword);

            var company = new Company
            {
                CompanyName = "Test Software Company",
                Description = "A company created for employer testing.",
                Address = "Karachi, Pakistan",
                ContactEmail = employerEmail,
                IsApproved = false
            };

            var employerUser = new User
            {
                FullName = "Test Employer",
                Email = employerEmail,
                PasswordHash = passwordData.Hash,
                PasswordSalt = passwordData.Salt,
                Role = UserRole.Employer,
                IsActive = true
            };

            var employer = new Employer
            {
                User = employerUser,
                Company = company,
                JobTitle = "HR Manager"
            };

            await context.Companies.AddAsync(company);
            await context.Employers.AddAsync(employer);
            await context.SaveChangesAsync();
        }

        // 3. Seed Test Student
        const string studentEmail = "student@test.com";
        const string studentPassword = "Student@123";

        var studentUser = await context.Users
            .FirstOrDefaultAsync(u => u.Email == studentEmail);

        if (studentUser == null)
        {
            var passwordData =
                AuthenticationService.HashPassword(studentPassword);

            studentUser = new User
            {
                FullName = "Test Student",
                Email = studentEmail,
                PasswordHash = passwordData.Hash,
                PasswordSalt = passwordData.Salt,
                Role = UserRole.Student,
                IsActive = true
            };

            await context.Users.AddAsync(studentUser);
            await context.SaveChangesAsync();
        }

        // Create Student profile if it does not already exist.
        bool studentProfileExists = await context.Students
            .AnyAsync(s => s.UserId == studentUser.Id);

        if (!studentProfileExists)
        {
            var studentProfile = new Student
            {
                UserId = studentUser.Id,
                StudentNumber = "STU-TEST-001",
                DegreeProgram = "BS Computer Science",
                PhoneNumber = "03001234567",
                CVFilePath = null
            };

            await context.Students.AddAsync(studentProfile);
            await context.SaveChangesAsync();
        }
    }
}
