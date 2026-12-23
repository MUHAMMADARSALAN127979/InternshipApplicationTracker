
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class StudentApplicationService
{
    private readonly IApplicationRepository _repository;
    private readonly ApplicationSubmissionService _submissionService;

    public StudentApplicationService(
        IApplicationRepository repository,
        ApplicationSubmissionService submissionService)
    {
        _repository = repository;
        _submissionService = submissionService;
    }

    public async Task<IEnumerable<Application>> GetMyApplicationsAsync(
        int userId)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        var student = await _repository.GetStudentByUserIdAsync(userId);

        if (student == null)
            throw new InvalidOperationException("Student profile not found.");

        return await _repository.GetByStudentIdAsync(student.Id);
    }

    public async Task<Application> ApplyAsync(
        int userId,
        int internshipId,
        string? coverLetter)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.");

        if (internshipId <= 0)
            throw new ArgumentException("Invalid internship ID.");

        var student = await _repository.GetStudentByUserIdAsync(userId);

        if (student == null)
            throw new InvalidOperationException("Student profile not found.");

        return await _submissionService.SubmitApplicationAsync(
            student.Id,
            internshipId,
            coverLetter);
    }
}
