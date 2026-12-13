using System.Text.Json.Serialization;

namespace VeterinerKlinikYonetimi.Models;

public sealed record VeterinarianDto(int Id, string Ad, string Uzmanlik);

public sealed record ServiceDto(int Id, string Ad, int SureDakika, decimal UcretTl);

public sealed record AppointmentDto(int Id, string Hayvan, string Hizmet, string Veteriner,
    DateTime BaslangicUtc, int SureDakika, decimal UcretTl,
    [property: JsonConverter(typeof(JsonStringEnumConverter<AppointmentStatus>))] AppointmentStatus Durum);

public sealed record ServiceReportDto(int HizmetId, string Hizmet, int RandevuSayisi,
    int TamamlananSayisi, decimal CiroTl);
