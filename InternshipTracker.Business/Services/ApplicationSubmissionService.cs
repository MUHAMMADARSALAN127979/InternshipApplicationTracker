
using System;
using System.IO;
using System.Security.Cryptography;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class ApplicationSubmissionService
{
    private readonly IApplicationRepository _repository;
    private readonly ApplicationValidationService _validation;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ApplicationSubmissionService(
        IApplicationRepository repository,
        ApplicationValidationService validation,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _validation = validation;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Application> SubmitApplicationAsync(
        int studentId,
        int internshipId,
        string? coverLetter)
    {
        var student = await _repository.GetStudentByIdAsync(studentId);

        if (student == null)
            throw new InvalidOperationException("Student not found.");

        var internship = await _repository.GetInternshipByIdAsync(internshipId);

        if (internship == null)
            throw new InvalidOperationException("Internship not found.");

        if (!internship.IsApproved || !internship.IsActive)
            throw new InvalidOperationException(
                "This internship is not available for applications.");

        // Check remaining internship positions.
        if (internship.AvailablePositions <= 0)
            throw new InvalidOperationException(
                "This internship has no available positions.");

        var submissionTime = _dateTimeProvider.UtcNow;

        if (_validation.IsDeadlinePassed(
            internship.ClosingDate, submissionTime))
        {
            throw new InvalidOperationException(
                "The application deadline has passed.");
        }

        if (!_validation.HasRequiredStudentInformation(student))
            throw new InvalidOperationException(
                "Please complete your required student information.");

        if (!_validation.HasValidCV(student))
            throw new InvalidOperationException(
                "Please upload your CV before applying.");

        if (string.IsNullOrWhiteSpace(student.User?.FullName))
            throw new InvalidOperationException(
                "Student name is required.");

        if (await _repository.ExistsAsync(studentId, internshipId))
            throw new InvalidOperationException(
                "You have already applied for this internship.");

        string originalCvPath = Path.GetFullPath(student.CVFilePath!);

        if (!File.Exists(originalCvPath))
            throw new InvalidOperationException(
                "The uploaded CV file could not be found.");

        string snapshotDirectory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "InternshipTracker",
            "ApplicationSnapshots");

        Directory.CreateDirectory(snapshotDirectory);

        string snapshotCvPath = Path.Combine(
            snapshotDirectory,
            $"{Guid.NewGuid():N}{Path.GetExtension(originalCvPath)}");

        File.Copy(originalCvPath, snapshotCvPath);

        try
        {
            byte[] cvBytes = await File.ReadAllBytesAsync(snapshotCvPath);

            string cvHash = Convert.ToHexString(
                SHA256.HashData(cvBytes));

            var application = new Application
            {
                StudentId = studentId,
                InternshipId = internshipId,
                Status = ApplicationStatus.Submitted,
                AppliedAt = submissionTime,
                CoverLetter = coverLetter
            };

            var snapshot = new ApplicationSnapshot
            {
                Application = application,
                StudentName = student.User.FullName,
                StudentNumber = student.StudentNumber,
                DegreeProgram = student.DegreeProgram,
                CVFilePath = snapshotCvPath,
                CVFileHash = cvHash
            };

            await _repository.AddAsync(application);
            await _repository.AddSnapshotAsync(snapshot);
            await _repository.SaveChangesAsync();

            return application;
        }
        catch
        {
            if (File.Exists(snapshotCvPath))
                File.Delete(snapshotCvPath);

            throw;
        }
    }
}
