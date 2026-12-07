namespace VeterinerKlinikYonetimi.Models;

public sealed record ClinicOverview(string Name, IReadOnlyList<ServiceSummary> Services);

public sealed record ServiceSummary(string Name, int DurationMinutes, int PriceKurus);
