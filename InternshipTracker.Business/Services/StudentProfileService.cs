using System;
using System.IO;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class StudentProfileService
{
    private readonly IApplicationRepository _repository;

    public StudentProfileService(IApplicationRepository repository)
    {
        _repository = repository;
    }

    public async Task<Student> GetProfileAsync(int userId)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        var student = await _repository.GetStudentByUserIdAsync(userId);

        if (student == null)
            throw new InvalidOperationException(
                "Student profile not found.");

        return student;
    }

    public async Task UpdateProfileAsync(
        int userId,
        string studentNumber,
        string degreeProgram,
        string? phoneNumber,
        string? cvFilePath)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        if (string.IsNullOrWhiteSpace(studentNumber))
            throw new ArgumentException("Student number is required.");

        if (string.IsNullOrWhiteSpace(degreeProgram))
            throw new ArgumentException("Degree program is required.");

        var student = await _repository.GetStudentByUserIdAsync(userId);

        if (student == null)
            throw new InvalidOperationException(
                "Student profile not found.");

        student.StudentNumber = studentNumber.Trim();
        student.DegreeProgram = degreeProgram.Trim();

        student.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : phoneNumber.Trim();

        if (!string.IsNullOrWhiteSpace(cvFilePath))
            student.CVFilePath = cvFilePath;

        await _repository.UpdateStudentAsync(student);
    }

    public async Task RemoveCvAsync(int userId)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        var student = await _repository.GetStudentByUserIdAsync(userId);

        if (student == null)
            throw new InvalidOperationException(
                "Student profile not found.");

        string? oldCvPath = student.CVFilePath;

        // Remove the CV reference from the database.
        student.CVFilePath = null;

        await _repository.UpdateStudentAsync(student);

        // Delete the physical file only if it belongs
        // to the application's managed StudentCVs folder.
        if (string.IsNullOrWhiteSpace(oldCvPath))
            return;

        try
        {
            string managedFolder = Path.GetFullPath(
                Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "InternshipTracker",
                    "StudentCVs"));

            string fullCvPath = Path.GetFullPath(oldCvPath);

            string? fileDirectory = Path.GetDirectoryName(fullCvPath);

            if (string.Equals(
                    fileDirectory,
                    managedFolder,
                    StringComparison.OrdinalIgnoreCase)
                && File.Exists(fullCvPath))
            {
                File.Delete(fullCvPath);
            }
        }
        catch (IOException)
        {
            // Database reference is already removed.
        }
        catch (UnauthorizedAccessException)
        {
            // Database reference is already removed.
        }
        catch (ArgumentException)
        {
            // Ignore invalid stored file paths.
        }
    }
}