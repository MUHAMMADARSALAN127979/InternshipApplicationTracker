
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class ApplicationValidationService
{
    public bool HasAlreadyApplied(
        IEnumerable<Application> applications,
        int studentId,
        int internshipId)
    {
        return applications.Any(a =>
            a.StudentId == studentId &&
            a.InternshipId == internshipId);
    }

    // Deadline is considered passed at the exact closing time.
    public bool IsDeadlinePassed(
        DateTime closingDate,
        DateTime currentDate)
    {
        return currentDate >= closingDate;
    }

    public bool HasValidCV(Student student)
    {
        return !string.IsNullOrWhiteSpace(student.CVFilePath);
    }

    public bool HasRequiredStudentInformation(Student student)
    {
        return !string.IsNullOrWhiteSpace(student.StudentNumber)
            && !string.IsNullOrWhiteSpace(student.DegreeProgram);
    }
}
