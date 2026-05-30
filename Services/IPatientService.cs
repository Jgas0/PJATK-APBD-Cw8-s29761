using HospitalApi.DTOs;

namespace HospitalApi.Services;

public interface IPatientService
{
    Task<List<PatientDto>> GetPatientsAsync(string? search, CancellationToken cancellationToken);
    Task<int> AssignBedToPatientAsync(string pesel, AssignBedRequestDto request, CancellationToken cancellationToken);
}
