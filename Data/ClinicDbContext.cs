using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Data;

public sealed class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();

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

        services.HasData(
            new Service { Id = 1, ClinicId = 1, Name = "Genel muayene", DurationMinutes = 30, PriceKurus = 60000 },
            new Service { Id = 2, ClinicId = 1, Name = "Aşı kontrolü", DurationMinutes = 20, PriceKurus = 35000 },
            new Service { Id = 3, ClinicId = 1, Name = "Diş kontrolü", DurationMinutes = 25, PriceKurus = 45000 });
    }
}
