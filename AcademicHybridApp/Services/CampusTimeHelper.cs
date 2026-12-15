namespace AcademicHybridApp.Services;

public static class CampusTimeHelper
{
    private static readonly Lazy<TimeZoneInfo> CampusZone = new(ResolveCampusTimeZone);

    public static DateTime ToCampusTime(DateTime utcOrUnspecified)
    {
        var utc = utcOrUnspecified.Kind == DateTimeKind.Utc
            ? utcOrUnspecified
            : DateTime.SpecifyKind(utcOrUnspecified, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, CampusZone.Value);
    }

    public static DateTime GetCampusNow() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, CampusZone.Value);

    public static bool IsScheduleStarted(DateOnly tanggal, TimeOnly jamMulai) =>
        tanggal.ToDateTime(jamMulai) <= GetCampusNow();

    private static TimeZoneInfo ResolveCampusTimeZone()
    {
        foreach (var id in new[] { "Asia/Jakarta", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        throw new TimeZoneNotFoundException("Zona waktu Asia/Jakarta atau SE Asia Standard Time tidak ditemukan.");
    }
}
