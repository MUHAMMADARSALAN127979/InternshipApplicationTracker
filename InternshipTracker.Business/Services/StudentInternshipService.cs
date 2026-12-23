
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Business.Services;

public class StudentInternshipService
{
    private readonly IInternshipRepository _repository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public StudentInternshipService(
        IInternshipRepository repository,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IEnumerable<Internship>> GetAvailableInternshipsAsync()
    {
        return await _repository.GetAvailableInternshipsAsync(
            _dateTimeProvider.UtcNow);
    }
}
