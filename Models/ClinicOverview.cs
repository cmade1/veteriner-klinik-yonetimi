namespace VeterinerKlinikYonetimi.Models;

public sealed record ClinicOverview(string Name, IReadOnlyList<ServiceSummary> Services, IReadOnlyList<HoursSummary> Hours);

public sealed record ServiceSummary(string Name, int DurationMinutes, int PriceKurus);

public sealed record HoursSummary(DayOfWeek Day, TimeOnly OpensAt, TimeOnly ClosesAt);
