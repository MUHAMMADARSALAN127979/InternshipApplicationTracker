
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Business.Services;
using InternshipTracker.Data.Context;
using InternshipTracker.Data.Repositories;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Tests;

public class UnitTest1
{
    // BR-5: Concurrent selection must not exceed available positions.
    [Fact]
    public async Task ConcurrentSelection_ShouldNotExceedAvailablePositions()
    {
        var connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=InternshipTracker_BR5_Test;Trusted_Connection=True;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        int firstApplicationId;
        int secondApplicationId;
        int companyId;
        int employerUserId;

        await using (var context = new ApplicationDbContext(options))
        {
            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            var user1 = new User
            {
                FullName = "Student One",
                Email = "student1@test.com",
                PasswordHash = "hash1",
                PasswordSalt = "salt1",
                Role = UserRole.Student
            };

            var user2 = new User
            {
                FullName = "Student Two",
                Email = "student2@test.com",
                PasswordHash = "hash2",
                PasswordSalt = "salt2",
                Role = UserRole.Student
            };

            var employerUser = new User
            {
                FullName = "Employer",
                Email = "employer@test.com",
                PasswordHash = "hash3",
                PasswordSalt = "salt3",
                Role = UserRole.Employer
            };

            var company = new Company
            {
                CompanyName = "Test Company",
                Description = "Test company",
                Address = "Karachi",
                ContactEmail = "company@test.com",
                IsApproved = true
            };

            context.Users.AddRange(user1, user2, employerUser);
            context.Companies.Add(company);
            await context.SaveChangesAsync();

            companyId = company.Id;
            employerUserId = employerUser.Id;

            var student1 = new Student
            {
                UserId = user1.Id,
                StudentNumber = "ST001",
                DegreeProgram = "Software Engineering",
                CVFilePath = "cv1.pdf"
            };

            var student2 = new Student
            {
                UserId = user2.Id,
                StudentNumber = "ST002",
                DegreeProgram = "Software Engineering",
                CVFilePath = "cv2.pdf"
            };

            context.Students.AddRange(student1, student2);

            var internship = new Internship
            {
                CompanyId = companyId,
                Title = "Software Intern",
                Description = "Test internship",
                RequiredSkills = "C#",
                AvailablePositions = 1,
                ClosingDate = DateTime.UtcNow.AddDays(10),
                IsApproved = true,
                IsActive = true
            };

            context.Internships.Add(internship);
            await context.SaveChangesAsync();

            var application1 = new Application
            {
                StudentId = student1.Id,
                InternshipId = internship.Id,
                Status = ApplicationStatus.InterviewScheduled
            };

            var application2 = new Application
            {
                StudentId = student2.Id,
                InternshipId = internship.Id,
                Status = ApplicationStatus.InterviewScheduled
            };

            context.Applications.AddRange(application1, application2);
            await context.SaveChangesAsync();

            firstApplicationId = application1.Id;
            secondApplicationId = application2.Id;
        }

        var task1 = SelectCandidateAsync(
            options, firstApplicationId, companyId, employerUserId);

        var task2 = SelectCandidateAsync(
            options, secondApplicationId, companyId, employerUserId);

        bool[] results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(result => result));

        await using var verificationContext =
            new ApplicationDbContext(options);

        int selectedCount = await verificationContext.Applications
            .CountAsync(a => a.Status == ApplicationStatus.Selected);

        Assert.Equal(1, selectedCount);
    }

    // BR-6: Snapshot must preserve original student information.
    [Fact]
    public async Task ApplicationSnapshot_ShouldPreserveOriginalStudentInformation()
    {
        var connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=InternshipTracker_BR6_Test;Trusted_Connection=True;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using (var context = new ApplicationDbContext(options))
        {
            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            var user = new User
            {
                FullName = "Original Student",
                Email = "br6student@test.com",
                PasswordHash = "hash",
                PasswordSalt = "salt",
                Role = UserRole.Student
            };

            var company = new Company
            {
                CompanyName = "BR6 Test Company",
                Description = "Test company",
                Address = "Karachi",
                ContactEmail = "br6company@test.com",
                IsApproved = true
            };

            context.Users.Add(user);
            context.Companies.Add(company);
            await context.SaveChangesAsync();

            var student = new Student
            {
                UserId = user.Id,
                StudentNumber = "BR6001",
                DegreeProgram = "Software Engineering",
                CVFilePath = "original_cv.pdf"
            };

            var internship = new Internship
            {
                CompanyId = company.Id,
                Title = "Software Intern",
                Description = "Test internship",
                RequiredSkills = "C#",
                AvailablePositions = 1,
                ClosingDate = DateTime.UtcNow.AddDays(10),
                IsApproved = true,
                IsActive = true
            };

            context.Students.Add(student);
            context.Internships.Add(internship);
            await context.SaveChangesAsync();

            var application = new Application
            {
                StudentId = student.Id,
                InternshipId = internship.Id,
                Status = ApplicationStatus.Submitted
            };

            var snapshot = new ApplicationSnapshot
            {
                Application = application,
                StudentName = "Original Student",
                StudentNumber = "BR6001",
                DegreeProgram = "Software Engineering",
                CVFilePath = "original_cv.pdf",
                CVFileHash = new string('A', 64)
            };

            context.Applications.Add(application);
            context.ApplicationSnapshots.Add(snapshot);
            await context.SaveChangesAsync();

            user.FullName = "Updated Student";
            student.StudentNumber = "BR6999";
            student.DegreeProgram = "Computer Science";
            await context.SaveChangesAsync();

            var savedSnapshot = await context.ApplicationSnapshots
                .FirstAsync(s => s.ApplicationId == application.Id);

            Assert.Equal("Original Student", savedSnapshot.StudentName);
            Assert.Equal("BR6001", savedSnapshot.StudentNumber);
            Assert.Equal("Software Engineering", savedSnapshot.DegreeProgram);
            Assert.Equal("original_cv.pdf", savedSnapshot.CVFilePath);
            Assert.Equal(new string('A', 64), savedSnapshot.CVFileHash);

            savedSnapshot.StudentName = "Changed Snapshot";

            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await context.SaveChangesAsync());
        }
    }

    // BR-6: Submission service must automatically create a CV snapshot.
    [Fact]
    public async Task SubmitApplication_ShouldAutomaticallyCreateSnapshot()
    {
        var connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=InternshipTracker_BR6_AutoTest;Trusted_Connection=True;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        string testFolder = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(testFolder);

        string cvPath = Path.Combine(testFolder, "student_cv.pdf");
        await File.WriteAllTextAsync(cvPath, "Test CV content");

        string? snapshotPath = null;

        try
        {
            await using var context = new ApplicationDbContext(options);

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            var user = new User
            {
                FullName = "Snapshot Student",
                Email = "snapshot@test.com",
                PasswordHash = "hash",
                PasswordSalt = "salt",
                Role = UserRole.Student,
                IsActive = true
            };

            var company = new Company
            {
                CompanyName = "Snapshot Company",
                Description = "Test company",
                Address = "Karachi",
                ContactEmail = "snapshotcompany@test.com",
                IsApproved = true
            };

            context.Users.Add(user);
            context.Companies.Add(company);
            await context.SaveChangesAsync();

            var student = new Student
            {
                UserId = user.Id,
                StudentNumber = "AUTO001",
                DegreeProgram = "Software Engineering",
                CVFilePath = cvPath
            };

            var internship = new Internship
            {
                CompanyId = company.Id,
                Title = "Software Intern",
                Description = "Test internship",
                RequiredSkills = "C#",
                AvailablePositions = 1,
                ClosingDate = DateTime.UtcNow.AddDays(10),
                IsApproved = true,
                IsActive = true
            };

            context.Students.Add(student);
            context.Internships.Add(internship);
            await context.SaveChangesAsync();

            var repository = new ApplicationRepository(context);

            var service = new ApplicationSubmissionService(
                repository,
                new ApplicationValidationService(),
                new SystemDateTimeProvider());

            var application = await service.SubmitApplicationAsync(
                student.Id,
                internship.Id,
                "Test cover letter");

            var snapshot = await context.ApplicationSnapshots
                .SingleAsync(s => s.ApplicationId == application.Id);

            snapshotPath = snapshot.CVFilePath;

            Assert.Equal("Snapshot Student", snapshot.StudentName);
            Assert.Equal("AUTO001", snapshot.StudentNumber);
            Assert.Equal("Software Engineering", snapshot.DegreeProgram);
            Assert.True(File.Exists(snapshot.CVFilePath));

            var copiedBytes = await File.ReadAllBytesAsync(
                snapshot.CVFilePath);

            var expectedHash = Convert.ToHexString(
                SHA256.HashData(copiedBytes));

            Assert.Equal(expectedHash, snapshot.CVFileHash);
            Assert.Equal(64, snapshot.CVFileHash.Length);
        }
        finally
        {
            if (snapshotPath != null && File.Exists(snapshotPath))
                File.Delete(snapshotPath);

            if (Directory.Exists(testFolder))
                Directory.Delete(testFolder, true);
        }
    }

    // TCP: Successful application review must publish a notification.
    [Fact]
    public async Task ReviewApplication_ShouldAutomaticallyPublishNotification()
    {
        var connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=InternshipTracker_TCP_Test;Trusted_Connection=True;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new ApplicationDbContext(options);

        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        var studentUser = new User
        {
            FullName = "TCP Student",
            Email = "tcpstudent@test.com",
            PasswordHash = "hash",
            PasswordSalt = "salt",
            Role = UserRole.Student,
            IsActive = true
        };

        var employerUser = new User
        {
            FullName = "TCP Employer",
            Email = "tcpemployer@test.com",
            PasswordHash = "hash",
            PasswordSalt = "salt",
            Role = UserRole.Employer,
            IsActive = true
        };

        var company = new Company
        {
            CompanyName = "TCP Test Company",
            Description = "Test",
            Address = "Karachi",
            ContactEmail = "tcpcompany@test.com",
            IsApproved = true
        };

        context.Users.AddRange(studentUser, employerUser);
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        var student = new Student
        {
            UserId = studentUser.Id,
            StudentNumber = "TCP001",
            DegreeProgram = "Software Engineering",
            CVFilePath = "cv.pdf"
        };

        var internship = new Internship
        {
            CompanyId = company.Id,
            Title = "Software Intern",
            Description = "Test",
            RequiredSkills = "C#",
            AvailablePositions = 1,
            ClosingDate = DateTime.UtcNow.AddDays(10),
            IsApproved = true,
            IsActive = true
        };

        context.Students.Add(student);
        context.Internships.Add(internship);
        await context.SaveChangesAsync();

        var application = new Application
        {
            StudentId = student.Id,
            InternshipId = internship.Id,
            Status = ApplicationStatus.Submitted
        };

        context.Applications.Add(application);
        await context.SaveChangesAsync();

        var publisher = new FakeNotificationPublisher();
        var repository = new ApplicationRepository(context);

        var service = new ApplicationReviewService(
            repository,
            new ApplicationStatusService(),
            new EmployerAuthorizationService(),
            new SystemDateTimeProvider(),
            publisher);

        await service.ReviewApplicationAsync(
            application.Id,
            company.Id,
            employerUser.Id,
            ApplicationStatus.UnderReview,
            "Application reviewed");

        Assert.Single(publisher.Messages);

        using var notification =
            JsonDocument.Parse(publisher.Messages[0]);

        Assert.Equal(
            "UnderReview",
            notification.RootElement
                .GetProperty("NewStatus").GetString());

        Assert.Equal(
            ApplicationStatus.UnderReview,
            application.Status);

        Assert.Single(await context.StatusHistories.ToListAsync());
    }

    // TCP: Successful candidate selection must publish a notification.
    [Fact]
    public async Task SelectApplication_ShouldAutomaticallyPublishNotification()
    {
        var connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=InternshipTracker_TCP_Selection_Test;Trusted_Connection=True;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new ApplicationDbContext(options);

        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        var studentUser = new User
        {
            FullName = "Selection Student",
            Email = "selectionstudent@test.com",
            PasswordHash = "hash",
            PasswordSalt = "salt",
            Role = UserRole.Student,
            IsActive = true
        };

        var employerUser = new User
        {
            FullName = "Selection Employer",
            Email = "selectionemployer@test.com",
            PasswordHash = "hash",
            PasswordSalt = "salt",
            Role = UserRole.Employer,
            IsActive = true
        };

        var company = new Company
        {
            CompanyName = "Selection Test Company",
            Description = "Test company",
            Address = "Karachi",
            ContactEmail = "selectioncompany@test.com",
            IsApproved = true
        };

        context.Users.AddRange(studentUser, employerUser);
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        var student = new Student
        {
            UserId = studentUser.Id,
            StudentNumber = "SEL001",
            DegreeProgram = "Software Engineering",
            CVFilePath = "cv.pdf"
        };

        var internship = new Internship
        {
            CompanyId = company.Id,
            Title = "Software Intern",
            Description = "Test internship",
            RequiredSkills = "C#",
            AvailablePositions = 1,
            ClosingDate = DateTime.UtcNow.AddDays(10),
            IsApproved = true,
            IsActive = true
        };

        context.Students.Add(student);
        context.Internships.Add(internship);
        await context.SaveChangesAsync();

        var application = new Application
        {
            StudentId = student.Id,
            InternshipId = internship.Id,
            Status = ApplicationStatus.InterviewScheduled
        };

        context.Applications.Add(application);
        await context.SaveChangesAsync();

        var publisher = new FakeNotificationPublisher();
        var repository = new ApplicationRepository(context);

        var service = new SelectionCapacityService(
            repository,
            new SystemDateTimeProvider(),
            publisher);

        await service.SelectApplicationAsync(
            application.Id,
            company.Id,
            employerUser.Id,
            "Candidate selected");

        Assert.Single(publisher.Messages);

        using var notification =
            JsonDocument.Parse(publisher.Messages[0]);

        Assert.Equal(
            "InterviewScheduled",
            notification.RootElement
                .GetProperty("PreviousStatus").GetString());

        Assert.Equal(
            "Selected",
            notification.RootElement
                .GetProperty("NewStatus").GetString());

        Assert.Equal(
            ApplicationStatus.Selected,
            application.Status);

        Assert.Single(await context.StatusHistories.ToListAsync());
    }

    // Fake publisher for testing without opening a real TCP connection.
    private sealed class FakeNotificationPublisher : INotificationPublisher
    {
        public List<string> Messages { get; } = new();

        public Task PublishAsync(string message)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    private static async Task<bool> SelectCandidateAsync(
        DbContextOptions<ApplicationDbContext> options,
        int applicationId,
        int companyId,
        int employerUserId)
    {
        await using var context = new ApplicationDbContext(options);

        var repository = new ApplicationRepository(context);

        return await repository.TrySelectApplicationAsync(
            applicationId,
            companyId,
            employerUserId,
            "Concurrency test",
            DateTime.UtcNow);
    }
}
