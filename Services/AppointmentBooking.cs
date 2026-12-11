using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Services;

public sealed class AppointmentBooking(ClinicDbContext db, PetRecords pets)
{
    private const int SlotStepMinutes = 15;

    public async Task<AppointmentAvailability> SearchAsync(ClaimsPrincipal user, int petId, int serviceId, DateOnly date)
    {
        if (!user.IsInRole(ClinicRoles.Member) || !await pets.OwnedBy(user).AnyAsync(pet => pet.Id == petId))
        {
            return new AppointmentAvailability(null, [], BookingFailure.Missing);
        }

        var service = await db.Services.AsNoTracking().SingleOrDefaultAsync(row => row.Id == serviceId);
        if (service is null)
        {
            return new AppointmentAvailability(null, [], BookingFailure.Missing);
        }

        if (date < ClinicClock.Today || date == DateOnly.MaxValue)
        {
            return new AppointmentAvailability(service, [], BookingFailure.InvalidDate);
        }

        var windows = await db.WorkHours.AsNoTracking()
            .Where(hour => hour.ClinicId == service.ClinicId && hour.Day == date.DayOfWeek)
            .Where(hour => hour.VeterinarianId == null ||
                hour.Veterinarian!.Services.Any(offered => offered.Id == serviceId))
            .Select(hour => new WorkingWindow(hour.VeterinarianId, hour.Veterinarian!.Name, hour.OpensAt, hour.ClosesAt))
            .ToListAsync();
        var clinic = windows.SingleOrDefault(window => window.VeterinarianId is null);
        var vets = windows.Where(window => window.VeterinarianId.HasValue).ToList();
        if (clinic is null || vets.Count == 0)
        {
            return new AppointmentAvailability(service, []);
        }

        var dayStart = ClinicClock.ToUtc(date, TimeOnly.MinValue);
        var dayEnd = ClinicClock.ToUtc(date.AddDays(1), TimeOnly.MinValue);
        var vetIds = vets.Select(vet => vet.VeterinarianId!.Value).ToArray();
        var busy = await db.Appointments.AsNoTracking()
            .Where(row => row.Status != AppointmentStatus.Rejected &&
                (row.PetId == petId || vetIds.Contains(row.VeterinarianId)) &&
                row.StartsAtUtc < dayEnd && dayStart < row.EndsAtUtc)
            .Select(row => new BusyPeriod(row.PetId, row.VeterinarianId, row.StartsAtUtc, row.EndsAtUtc))
            .ToListAsync();

        var now = DateTime.UtcNow;
        var slots = new List<AppointmentSlot>();
        foreach (var vet in vets.OrderBy(vet => vet.VeterinarianName))
        {
            var veterinarianId = vet.VeterinarianId!.Value;
            var opens = clinic.OpensAt > vet.OpensAt ? clinic.OpensAt : vet.OpensAt;
            var closes = clinic.ClosesAt < vet.ClosesAt ? clinic.ClosesAt : vet.ClosesAt;
            var firstMinute = (int)Math.Ceiling(opens.ToTimeSpan().TotalMinutes / SlotStepMinutes) * SlotStepMinutes;
            var finishMinute = closes.ToTimeSpan().TotalMinutes;

            for (var minute = firstMinute; minute + service.DurationMinutes <= finishMinute; minute += SlotStepMinutes)
            {
                var time = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute));
                var start = ClinicClock.ToUtc(date, time);
                var end = start.AddMinutes(service.DurationMinutes);

                if (start > now && !busy.Any(period =>
                    (period.PetId == petId || period.VeterinarianId == veterinarianId) &&
                    period.StartsAt < end && start < period.EndsAt))
                {
                    slots.Add(new AppointmentSlot(veterinarianId, vet.VeterinarianName!, time));
                }
            }
        }

        return new AppointmentAvailability(service, slots);
    }

    public async Task<BookingResult> BookAsync(ClaimsPrincipal user, int petId, int serviceId, int veterinarianId,
        DateOnly date, TimeOnly startTime, int quotedDurationMinutes, int quotedPriceKurus)
    {
        // SQLite serializes writes so the availability check and insert cannot be interleaved.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var availability = await SearchAsync(user, petId, serviceId, date);
        if (availability.Failure is { } failure)
        {
            return new BookingResult(null, failure);
        }

        var service = availability.Service!;
        if (service.DurationMinutes != quotedDurationMinutes || service.PriceKurus != quotedPriceKurus)
        {
            return new BookingResult(null, BookingFailure.TermsChanged);
        }

        if (!availability.Slots.Any(slot => slot.VeterinarianId == veterinarianId && slot.StartTime == startTime))
        {
            return new BookingResult(null, BookingFailure.Unavailable);
        }

        var startsAtUtc = ClinicClock.ToUtc(date, startTime);
        var appointment = new Appointment
        {
            PetId = petId,
            ServiceId = serviceId,
            VeterinarianId = veterinarianId,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = startsAtUtc.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            PriceKurus = service.PriceKurus,
            Status = AppointmentStatus.Pending
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new BookingResult(appointment.Id);
    }

    public Task<List<AppointmentDetails>> MemberListAsync(ClaimsPrincipal user) =>
        Project(MemberAppointments(user).OrderByDescending(row => row.StartsAtUtc)).ToListAsync();

    public Task<AppointmentDetails?> MemberDetailAsync(ClaimsPrincipal user, int id) =>
        Project(MemberAppointments(user).Where(row => row.Id == id)).SingleOrDefaultAsync();

    private IQueryable<Appointment> MemberAppointments(ClaimsPrincipal user)
    {
        var ownedPets = pets.OwnedBy(user);
        return db.Appointments.AsNoTracking().Where(row => ownedPets.Any(pet => pet.Id == row.PetId));
    }

    private static IQueryable<AppointmentDetails> Project(IQueryable<Appointment> appointments) =>
        appointments.Select(row => new AppointmentDetails(row.Id, row.Pet.Name, row.Service.Name, row.Veterinarian.Name,
            row.StartsAtUtc, row.EndsAtUtc, row.DurationMinutes, row.PriceKurus, row.Status));

    private sealed record WorkingWindow(int? VeterinarianId, string? VeterinarianName, TimeOnly OpensAt, TimeOnly ClosesAt);
    private sealed record BusyPeriod(int PetId, int VeterinarianId, DateTime StartsAt, DateTime EndsAt);
}

public enum BookingFailure { Missing, InvalidDate, Unavailable, TermsChanged }

public sealed record AppointmentAvailability(Service? Service, IReadOnlyList<AppointmentSlot> Slots, BookingFailure? Failure = null);

public sealed record BookingResult(int? AppointmentId, BookingFailure? Failure = null);
