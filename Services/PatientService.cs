using Microsoft.EntityFrameworkCore;
using HospitalApi.Data;
using HospitalApi.DTOs;
using HospitalApi.Exceptions;
using HospitalApi.Models;

namespace HospitalApi.Services;

public class PatientService : IPatientService
{
    private readonly HospitalContext _context;

    public PatientService(HospitalContext context)
    {
        _context = context;
    }

    public async Task<List<PatientDto>> GetPatientsAsync(string? search, CancellationToken cancellationToken)
    {
        var query = _context.Patients
            .AsNoTracking()
            .Include(p => p.Admissions)
                .ThenInclude(a => a.Ward)
            .Include(p => p.BedAssignments)
                .ThenInclude(ba => ba.Bed)
                    .ThenInclude(b => b.BedType)
            .Include(p => p.BedAssignments)
                .ThenInclude(ba => ba.Bed)
                    .ThenInclude(b => b.Room)
                        .ThenInclude(r => r.Ward)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, $"%{search}%") ||
                EF.Functions.Like(p.LastName, $"%{search}%"));
        }

        var patients = await query.ToListAsync(cancellationToken);

        return patients.Select(MapToPatientDto).ToList();
    }

    public async Task<int> AssignBedToPatientAsync(
        string pesel,
        AssignBedRequestDto request,
        CancellationToken cancellationToken)
    {
        // 1. Sprawdź czy pacjent istnieje
        var patientExists = await _context.Patients
            .AnyAsync(p => p.Pesel == pesel, cancellationToken);

        if (!patientExists)
            throw new NotFoundException($"Pacjent z peselem '{pesel}' nie istnieje.");

        // 2. Sprawdź czy podany oddział istnieje
        var ward = await _context.Wards
            .FirstOrDefaultAsync(w => w.Name == request.Ward, cancellationToken);

        if (ward is null)
            throw new NotFoundException($"Oddział '{request.Ward}' nie istnieje.");

        // 3. Sprawdź czy podany typ łóżka istnieje
        var bedType = await _context.BedTypes
            .FirstOrDefaultAsync(bt => bt.Name == request.BedType, cancellationToken);

        if (bedType is null)
            throw new NotFoundException($"Typ łóżka '{request.BedType}' nie istnieje.");

        // 4. Znajdź wolne łóżko — pasujący typ i oddział, niezajęte w danym okresie
        var freeBed = await _context.Beds
            .Where(b => b.BedTypeId == bedType.Id && b.Room.WardId == ward.Id)
            .Where(b => !b.BedAssignments.Any(ba =>
                ba.From < (request.To ?? DateTime.MaxValue) &&
                (ba.To == null || ba.To > request.From)))
            .FirstOrDefaultAsync(cancellationToken);

        if (freeBed is null)
            throw new NotFoundException(
                $"Brak wolnego łóżka typu '{request.BedType}' " +
                $"na oddziale '{request.Ward}' w podanym przedziale czasowym.");

        // 5. Utwórz przypisanie łóżka
        var assignment = new BedAssignment
        {
            PatientPesel = pesel,
            BedId = freeBed.Id,
            From = request.From,
            To = request.To
        };

        _context.BedAssignments.Add(assignment);
        await _context.SaveChangesAsync(cancellationToken);

        return assignment.Id;
    }

    // Prywatna metoda mapująca — oddziela logikę mapowania od logiki biznesowej
    private static PatientDto MapToPatientDto(Patient patient)
    {
        return new PatientDto
        {
            Pesel = patient.Pesel.Trim(),
            FirstName = patient.FirstName,
            LastName = patient.LastName,
            Age = patient.Age,
            Sex = patient.Sex ? "Male" : "Female",
            Admissions = patient.Admissions.Select(a => new AdmissionDto
            {
                Id = a.Id,
                AdmissionDate = a.AdmissionDate,
                DischargeDate = a.DischargeDate,
                Ward = new WardDto
                {
                    Id = a.Ward.Id,
                    Name = a.Ward.Name,
                    Description = a.Ward.Description
                }
            }).ToList(),
            BedAssignments = patient.BedAssignments.Select(ba => new BedAssignmentResponseDto
            {
                Id = ba.Id,
                From = ba.From,
                To = ba.To,
                Bed = new BedDto
                {
                    Id = ba.Bed.Id,
                    BedType = new BedTypeDto
                    {
                        Id = ba.Bed.BedType.Id,
                        Name = ba.Bed.BedType.Name,
                        Description = ba.Bed.BedType.Description
                    },
                    Room = new RoomDto
                    {
                        Id = ba.Bed.Room.Id,
                        HasTv = ba.Bed.Room.HasTv,
                        Ward = new WardDto
                        {
                            Id = ba.Bed.Room.Ward.Id,
                            Name = ba.Bed.Room.Ward.Name,
                            Description = ba.Bed.Room.Ward.Description
                        }
                    }
                }
            }).ToList()
        };
    }
}
