namespace AcademicHybridApp.Services;

public class LocationResult
{
    public bool IsSuccess { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public double? Accuracy { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public bool IsPermissionDeniedPermanently { get; init; }
}

public class LocationService
{
    private static readonly TimeSpan LocationTimeout = TimeSpan.FromSeconds(15);

    public async Task<LocationResult> GetCurrentLocationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (status != PermissionStatus.Granted)
            {
                var isPermanentlyDenied = status switch
                {
                    PermissionStatus.Restricted => true,
                    PermissionStatus.Denied => !Permissions.ShouldShowRationale<Permissions.LocationWhenInUse>(),
                    _ => false
                };

                return new LocationResult
                {
                    IsSuccess = false,
                    IsPermissionDeniedPermanently = isPermanentlyDenied,
                    ErrorMessage = isPermanentlyDenied
                        ? "Izin lokasi ditolak permanen. Buka Pengaturan aplikasi di perangkat Anda lalu aktifkan izin Lokasi untuk AcademicHybridApp."
                        : "Izin lokasi diperlukan untuk mencatat check-in kehadiran."
                };
            }

            var request = new GeolocationRequest(GeolocationAccuracy.Medium, LocationTimeout);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(LocationTimeout.Add(TimeSpan.FromSeconds(2)));

            var location = await Geolocation.Default.GetLocationAsync(request, cts.Token);
            if (location is null)
            {
                return new LocationResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Lokasi perangkat tidak tersedia saat ini. Pastikan GPS aktif dan berada di area dengan sinyal baik, lalu coba lagi."
                };
            }

            double? akurasi = location.Accuracy is > 0 ? location.Accuracy : null;

            return new LocationResult
            {
                IsSuccess = true,
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                Accuracy = akurasi,
                Timestamp = DateTimeOffset.Now
            };
        }
        catch (FeatureNotSupportedException)
        {
            return new LocationResult
            {
                IsSuccess = false,
                ErrorMessage = "Perangkat ini tidak mendukung layanan lokasi (GPS)."
            };
        }
        catch (FeatureNotEnabledException)
        {
            return new LocationResult
            {
                IsSuccess = false,
                ErrorMessage = "Layanan lokasi (GPS) pada perangkat sedang nonaktif. Aktifkan GPS terlebih dahulu, lalu coba lagi."
            };
        }
        catch (PermissionException)
        {
            return new LocationResult
            {
                IsSuccess = false,
                IsPermissionDeniedPermanently = true,
                ErrorMessage = "Izin akses lokasi ditolak oleh sistem. Buka Pengaturan aplikasi dan izinkan akses Lokasi."
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new LocationResult
            {
                IsSuccess = false,
                ErrorMessage = "Pengambilan lokasi dibatalkan oleh pengguna."
            };
        }
        catch (OperationCanceledException)
        {
            return new LocationResult
            {
                IsSuccess = false,
                ErrorMessage = "Waktu pengambilan lokasi habis (timeout). Pastikan GPS aktif dan coba lagi."
            };
        }
        catch (Exception ex)
        {
            return new LocationResult
            {
                IsSuccess = false,
                ErrorMessage = $"Gagal mengambil lokasi perangkat: {ex.Message}"
            };
        }
    }
}
