
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class EmployerAuthorizationService
{
    public bool CanAccessApplication(
        Application application,
        int employerCompanyId)
    {
        return application.Internship != null
            && application.Internship.CompanyId == employerCompanyId;
    }
}
