using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Data;

public sealed class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<WorkHour> WorkHours => Set<WorkHour>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var clinics = modelBuilder.Entity<Clinic>();
        clinics.Property(clinic => clinic.Name).HasMaxLength(120);
        clinics.HasData(new Clinic { Id = 1, Name = "Örnek Veteriner Kliniği" });

        var services = modelBuilder.Entity<Service>();
        services.Property(service => service.Name).HasMaxLength(100);
        services.HasOne(service => service.Clinic)
            .WithMany(clinic => clinic.Services)
            .HasForeignKey(service => service.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        var veterinarians = modelBuilder.Entity<Veterinarian>();
        veterinarians.Property(vet => vet.Name).HasMaxLength(120);
        veterinarians.Property(vet => vet.Specialty).HasMaxLength(200);
        veterinarians.HasOne(vet => vet.User).WithOne()
            .HasForeignKey<Veterinarian>(vet => vet.UserId).OnDelete(DeleteBehavior.Restrict);
        veterinarians.HasMany(vet => vet.Services).WithMany(service => service.Veterinarians)
            .UsingEntity("VeterinarianServices");

        var hours = modelBuilder.Entity<WorkHour>();
        hours.HasOne(row => row.Clinic).WithMany(clinic => clinic.WorkHours)
            .HasForeignKey(row => row.ClinicId).OnDelete(DeleteBehavior.Restrict);
        hours.HasOne(row => row.Veterinarian).WithMany()
            .HasForeignKey(row => row.VeterinarianId).OnDelete(DeleteBehavior.Cascade);
        hours.HasIndex(row => new { row.ClinicId, row.Day }).IsUnique().HasFilter("VeterinarianId IS NULL");
        hours.HasIndex(row => new { row.VeterinarianId, row.Day }).IsUnique().HasFilter("VeterinarianId IS NOT NULL");

        var pets = modelBuilder.Entity<Pet>();
        pets.Property(pet => pet.Name).HasMaxLength(80);
        pets.Property(pet => pet.Species).HasMaxLength(60);
        pets.Property(pet => pet.Breed).HasMaxLength(80);
        pets.HasOne(pet => pet.Owner).WithMany().HasForeignKey(pet => pet.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        pets.ToTable(table => table.HasCheckConstraint("CK_Pets_PositiveWeight", "WeightGrams > 0"));

        var vaccinations = modelBuilder.Entity<Vaccination>();
        vaccinations.Property(vaccine => vaccine.Name).HasMaxLength(100);
        vaccinations.HasOne(vaccine => vaccine.Pet).WithMany(pet => pet.Vaccinations)
            .HasForeignKey(vaccine => vaccine.PetId).OnDelete(DeleteBehavior.Cascade);
        vaccinations.ToTable(table => table.HasCheckConstraint("CK_Vaccinations_NextDoseAfterApplication",
            "NextDoseOn > AppliedOn"));

        var appointments = modelBuilder.Entity<Appointment>();
        appointments.HasOne(row => row.Pet).WithMany().OnDelete(DeleteBehavior.Restrict);
        appointments.HasOne(row => row.Service).WithMany().OnDelete(DeleteBehavior.Restrict);
        appointments.HasOne(row => row.Veterinarian).WithMany().OnDelete(DeleteBehavior.Restrict);
        appointments.HasIndex(row => new { row.VeterinarianId, row.StartsAtUtc });
        appointments.HasIndex(row => new { row.PetId, row.StartsAtUtc });
        appointments.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Appointments_EndAfterStart", "EndsAtUtc > StartsAtUtc");
            table.HasCheckConstraint("CK_Appointments_Duration", "DurationMinutes > 0");
            table.HasCheckConstraint("CK_Appointments_Price", "PriceKurus >= 0");
        });

        services.HasData(
            new Service { Id = 1, ClinicId = 1, Name = "Genel muayene", DurationMinutes = 30, PriceKurus = 60000 },
            new Service { Id = 2, ClinicId = 1, Name = "Aşı kontrolü", DurationMinutes = 20, PriceKurus = 35000 },
            new Service { Id = 3, ClinicId = 1, Name = "Diş kontrolü", DurationMinutes = 25, PriceKurus = 45000 });
    }
}
