
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class ApplicationStatusService
{
    public bool IsValidTransition(
        ApplicationStatus currentStatus,
        ApplicationStatus newStatus)
    {
        return currentStatus switch
        {
            ApplicationStatus.Submitted =>
                newStatus == ApplicationStatus.UnderReview ||
                newStatus == ApplicationStatus.Withdrawn,

            ApplicationStatus.UnderReview =>
                newStatus == ApplicationStatus.Shortlisted ||
                newStatus == ApplicationStatus.Rejected,

            ApplicationStatus.Shortlisted =>
                newStatus == ApplicationStatus.InterviewScheduled ||
                newStatus == ApplicationStatus.Rejected,

            ApplicationStatus.InterviewScheduled =>
                newStatus == ApplicationStatus.Selected ||
                newStatus == ApplicationStatus.Rejected,

            // Final statuses cannot be changed.
            ApplicationStatus.Selected => false,
            ApplicationStatus.Rejected => false,
            ApplicationStatus.Withdrawn => false,

            _ => false
        };
    }
}
