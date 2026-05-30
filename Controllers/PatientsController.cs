using Microsoft.AspNetCore.Mvc;
using HospitalApi.DTOs;
using HospitalApi.Services;

namespace HospitalApi.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;

    public PatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    // GET /api/patients?search=...
    [HttpGet]
    public async Task<IActionResult> GetPatients(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var result = await _patientService.GetPatientsAsync(search, cancellationToken);
        return Ok(result);
    }

    // POST /api/patients/{pesel}/bedassignments
    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> AssignBed(
        string pesel,
        [FromBody] AssignBedRequestDto request,
        CancellationToken cancellationToken)
    {
        var newId = await _patientService.AssignBedToPatientAsync(pesel, request, cancellationToken);
        return Created($"/api/patients/{pesel}/bedassignments/{newId}", new { id = newId });
    }
}
