using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Services;

public sealed class AppointmentRecords(ClinicDbContext db, PetRecords pets)
{
    public const int MaxNoteLength = 2000;

    public IQueryable<Appointment> OwnedBy(ClaimsPrincipal user)
    {
        var ownedPets = pets.OwnedBy(user);
        return db.Appointments.Where(row => ownedPets.Any(pet => pet.Id == row.PetId));
    }

    private IQueryable<Appointment> AssignedTo(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.Appointments.Where(row => row.Veterinarian.UserId == userId);
    }

    public IQueryable<Appointment> VisibleTo(ClaimsPrincipal user)
    {
        if (user.IsInRole(ClinicRoles.Admin))
        {
            return db.Appointments;
        }

        if (user.IsInRole(ClinicRoles.Veterinarian))
        {
            return AssignedTo(user);
        }

        return user.IsInRole(ClinicRoles.Member) ? OwnedBy(user) : db.Appointments.Where(_ => false);
    }

    public Task<List<AppointmentDetails>> ListAsync(ClaimsPrincipal user) =>
        Project(VisibleTo(user).OrderByDescending(row => row.StartsAtUtc)).ToListAsync();

    public Task<AppointmentDetails?> DetailAsync(ClaimsPrincipal user, int id) =>
        Project(VisibleTo(user).Where(row => row.Id == id)).SingleOrDefaultAsync();

    private static IQueryable<AppointmentDetails> Project(IQueryable<Appointment> appointments) =>
        appointments.Select(row => new AppointmentDetails(row.Id, row.Pet.Name, row.Service.Name, row.Veterinarian.Name,
            row.StartsAtUtc, row.EndsAtUtc, row.DurationMinutes, row.PriceKurus, row.Status,
            row.PetId, row.ServiceId, row.Revision, row.ExaminationNote));

    public async Task<BookingFailure?> ApplyAsync(ClaimsPrincipal user, int id, int revision,
        AppointmentAction action, string? note = null)
    {
        var scope = action switch
        {
            AppointmentAction.Delete when user.IsInRole(ClinicRoles.Member) => OwnedBy(user),
            AppointmentAction.Approve or AppointmentAction.Reject when user.IsInRole(ClinicRoles.Admin)
                => db.Appointments,
            AppointmentAction.Approve or AppointmentAction.Reject or AppointmentAction.Complete
                when user.IsInRole(ClinicRoles.Veterinarian) => AssignedTo(user),
            _ => null
        };
        if (scope is null)
        {
            return BookingFailure.Missing;
        }

        // A member may have rescheduled the visit since a veterinarian opened the form.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var appointment = await scope.SingleOrDefaultAsync(row => row.Id == id);
        if (appointment is null)
        {
            return BookingFailure.Missing;
        }

        var requiredStatus = action == AppointmentAction.Complete ? AppointmentStatus.Approved : AppointmentStatus.Pending;
        if (appointment.Revision != revision || appointment.Status != requiredStatus)
        {
            return BookingFailure.Changed;
        }

        switch (action)
        {
            case AppointmentAction.Delete:
                db.Appointments.Remove(appointment);
                break;
            case AppointmentAction.Approve:
                appointment.Status = AppointmentStatus.Approved;
                break;
            case AppointmentAction.Reject:
                appointment.Status = AppointmentStatus.Rejected;
                break;
            case AppointmentAction.Complete:
                if (appointment.StartsAtUtc > DateTime.UtcNow)
                {
                    return BookingFailure.TooEarly;
                }

                note = note?.ReplaceLineEndings("\n");
                if (string.IsNullOrWhiteSpace(note) || note.Length > MaxNoteLength)
                {
                    return BookingFailure.InvalidNote;
                }

                appointment.ExaminationNote = note.Trim();
                appointment.Status = AppointmentStatus.Completed;
                break;
        }

        appointment.Revision++;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }
}

public enum AppointmentAction { Delete, Approve, Reject, Complete }
