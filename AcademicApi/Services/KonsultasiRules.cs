using AcademicApi.Models;

namespace AcademicApi.Services;

public static class KonsultasiRules
{
    private static readonly Lazy<TimeZoneInfo> CampusTimeZone = new(ResolveCampusTimeZone);

    private static readonly HashSet<string> SlotLockingStatuses = new(StringComparer.Ordinal)
    {
        KonstantaPerwalian.StatusKonsultasi.Diajukan,
        KonstantaPerwalian.StatusKonsultasi.Disetujui,
        KonstantaPerwalian.StatusKonsultasi.Selesai
    };

    private static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new(StringComparer.Ordinal)
    {
        [KonstantaPerwalian.StatusKonsultasi.Diajukan] = new(StringComparer.Ordinal)
        {
            KonstantaPerwalian.StatusKonsultasi.Disetujui,
            KonstantaPerwalian.StatusKonsultasi.Ditolak,
            KonstantaPerwalian.StatusKonsultasi.Dibatalkan
        },
        [KonstantaPerwalian.StatusKonsultasi.Disetujui] = new(StringComparer.Ordinal)
        {
            KonstantaPerwalian.StatusKonsultasi.Selesai,
            KonstantaPerwalian.StatusKonsultasi.Dibatalkan
        }
    };

    public static TimeZoneInfo GetCampusTimeZone() => CampusTimeZone.Value;

    public static DateTime GetCampusNow(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return TimeZoneInfo.ConvertTimeFromUtc(timeProvider.GetUtcNow().UtcDateTime, GetCampusTimeZone());
    }

    public static DateTime ToCampusDateTime(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, GetCampusTimeZone()).DateTime;

    public static bool IsSlotLockedByStatus(string status) =>
        SlotLockingStatuses.Contains(status);

    public static bool CanTransition(string dari, string ke) =>
        AllowedTransitions.TryGetValue(dari, out var allowed) && allowed.Contains(ke);

    public static bool IsScheduleInPast(DateOnly tanggal, TimeOnly jamMulai, TimeProvider timeProvider)
    {
        var scheduleStart = tanggal.ToDateTime(jamMulai);
        return scheduleStart <= GetCampusNow(timeProvider);
    }

    public static bool IsCheckInTooFarInFuture(DateTimeOffset waktuCheckIn, TimeProvider timeProvider, int maxFutureMinutes = 5)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return waktuCheckIn.UtcDateTime > timeProvider.GetUtcNow().UtcDateTime.AddMinutes(maxFutureMinutes);
    }

    public static bool IsWithinCheckInWindow(
        DateOnly tanggalJadwal,
        TimeOnly jamMulai,
        DateTimeOffset waktuCheckIn,
        int menitSebelum = 30,
        int menitSesudah = 60)
    {
        var campusCheckIn = ToCampusDateTime(waktuCheckIn);
        if (DateOnly.FromDateTime(campusCheckIn) != tanggalJadwal)
        {
            return false;
        }

        var scheduleStart = tanggalJadwal.ToDateTime(jamMulai);
        return campusCheckIn >= scheduleStart.AddMinutes(-menitSebelum)
            && campusCheckIn <= scheduleStart.AddMinutes(menitSesudah);
    }

    public static string? ValidateCheckInLocation(double lat, double lon, double? akurasi)
    {
        if (!double.IsFinite(lat) || lat < -90 || lat > 90)
        {
            return "Latitude harus berada di antara -90 dan 90.";
        }

        if (!double.IsFinite(lon) || lon < -180 || lon > 180)
        {
            return "Longitude harus berada di antara -180 dan 180.";
        }

        if (akurasi.HasValue && (!double.IsFinite(akurasi.Value) || akurasi.Value <= 0))
        {
            return "Akurasi lokasi harus lebih besar dari 0.";
        }

        return null;
    }

    private static TimeZoneInfo ResolveCampusTimeZone()
    {
        foreach (var id in new[] { "Asia/Jakarta", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        throw new TimeZoneNotFoundException("Zona waktu kampus (Asia/Jakarta atau SE Asia Standard Time) tidak ditemukan.");
    }
}
