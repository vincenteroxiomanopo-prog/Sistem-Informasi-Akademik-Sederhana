# Filum Shared Context — AcademicSystem
Updated: 2026-12-16T06:52:21.479Z

## Recent Prompts & Outcomes
- **Turn #1** (gemini-4-hydrogen / effort: high, status: completed): /ponytail 
Konteks proyek: Gerbang 1 (database & migration `AddKonsultasiPerwalian`), Gerbang 2 (16 endpoint jadwal & konsultasi), dan Gerbang 3 (endpoint check-in ke-17, `ActiveUserService`, `LocationService`, 5 halaman Mode Dosen, dan 8 halaman Mode Mahasiswa) sudah selesai dan ter-commit pada branch `main` (`b029d40`).

Pada sesi ini, kerjakan **PERBAIKAN GERBANG 1–3** secara presisi dan terukur. Jangan mulai atau membaca bagian Gerbang 4 (offline SQLite/sinkronisasi) pada sesi ini.

Baca hanya bagian berikut dari `.agents/MASTER_PROMPT_v3.md` bila diperlukan untuk aturan detail (jangan baca seluruh file atau melampirkan dokumen PDF):
- Bagian 2.4, 2.5, dan 2.6 (Batasan, Standar Implementasi, dan Kejujuran Verifikasi)
- Bagian 3 (Keputusan Q-01 s.d. Q-12)

Aturan batas ruang lingkup:
- Ubah **HANYA** file-file yang tercantum secara eksplisit pada daftar pekerjaan di bawah ini.
- Jangan lakukan refactoring di luar ruang lingkup, jangan menambah migration baru, dan **JANGAN melakukan `git commit`**.
- Di akhir laporan, tampilkan output `git status --short` serta daftar file yang berubah dan usulan pesan commit terpisah untuk **Bagian A** dan **Bagian B** agar saya dapat menjalankan `git add` per bagian.

Sebelum menulis kode, periksa file aktual berikut agar seluruh tipe data, route, dan pola DI 100% selaras:
- `AcademicApi/Controllers/MahasiswaController.cs`, `KonsultasiController.cs`, `AcademicApi/DTOs/KonsultasiActionDtos.cs`, `AcademicApi/Services/KonsultasiRules.cs`, `AcademicApi/Data/AcademicDbContext.cs`, `AcademicApi/Program.cs`
- `AcademicHybridApp/MauiProgram.cs`, `AcademicHybridApp/Services/ApiServiceBase.cs`, `DosenService.cs`, `MahasiswaService.cs`, `JadwalKonsultasiService.cs`, `KonsultasiService.cs`, `ServiceResult.cs`, `CampusTimeHelper.cs`, `LocationService.cs`
- `AcademicHybridApp/Components/Shared/ConnectivityIndicator.razor`
- `AcademicHybridApp/Components/Pages/ModeMahasiswa/CheckIn.razor`

Kerjakan seluruh item perbaikan berikut:

#### BAGIAN A — Perbaikan Backend & Konsistensi Kontrak (#1, #3, #7, #8, #10)
1. **[#1] Perbaiki Bug `PutMahasiswa` (`AcademicApi/Controllers/MahasiswaController.cs`):**
   - Di dalam method `PutMahasiswa`, hapus blok salinan dari `DeleteMahasiswa` (`if (await _context.Konsultasi.AnyAsync(k => k.MahasiswaId == id))`) yang keliru mengembalikan `409 Conflict` dengan pesan "tidak dapat dihapus".
   - Pertahankan guard Q-08 yang benar di bawahnya (hanya menolak `409` jika `DosenId` diubah saat mahasiswa memiliki konsultasi berstatus `Diajukan` atau `Disetujui`). Pastikan blok guard pada `DeleteMahasiswa` dan `DeleteDosen` tetap utuh.

2. **[#3 & #10] Validasi Nullable `CheckInRequestDto` & Sentralisasi Rule (`AcademicApi/DTOs/KonsultasiActionDtos.cs`, `AcademicApi/Services/KonsultasiRules.cs`, `AcademicApi/Controllers/KonsultasiController.cs`):**
   - Pada `CheckInRequestDto`, ubah properti menjadi nullable agar payload kosong atau tanpa koordinat tertolak `400 Bad Request` dan tidak lolos sebagai `(0, 0)`:
     - `[Required(ErrorMessage = "Waktu check-in wajib diisi.")] public DateTimeOffset? WaktuCheckIn { get; set; }`
     - `[Required(ErrorMessage = "Latitude wajib diisi.")] [Range(-90, 90, ErrorMessage = "Latitude harus berada di antara -90 dan 90.")] public double? Latitude { get; set; }`
     - `[Required(ErrorMessage = "Longitude wajib diisi.")] [Range(-180, 180, ErrorMessage = "Longitude harus berada di antara -180 dan 180.")] public double? Longitude { get; set; }`
   - Pada `KonsultasiRules.cs`, buat method statis dengan tanda tangan pasti:
     `public static string? ValidateCheckInLocation(double lat, double lon, double? akurasi)`
     yang memeriksa secara berurutan: `lat`, `lon`, lalu `akurasi` (`> 0` bila diisi), mengembalikan `null` jika valid atau pesan error persis sama dengan implementasi controller saat ini, serta tetap mempertahankan pemeriksaan `double.IsFinite` sebagai lapis kedua setelah `[Range]`.
   - Pada `KonsultasiController.cs` (parameter `request`), panggil `KonsultasiRules.ValidateCheckInLocation(request.Latitude!.Value, request.Longitude!.Value, request.AkurasiLokasi)` **tetap pada posisi yang sama** dengan blok lama di controller (setelah pemeriksaan status, metode, dan duplikat check-in, sebelum pemeriksaan waktu) serta gunakan `request.WaktuCheckIn!.Value`.

3. **[#7] Fail-Fast Zona Waktu Startup (`AcademicApi/Program.cs`):**
   - Tepat setelah `var app = builder.Build();`, panggil `_ = AcademicApi.Services.KonsultasiRules.GetCampusTimeZone();` agar kegagalan konfigurasi zona waktu terdeteksi saat startup, bukan saat request pertama masuk.

4. **[#8] Konverter `DateTimeKind.Utc` pada EF Core SQLite (`AcademicApi/Data/AcademicDbContext.cs`):**
   - Tambahkan `ValueConverter<DateTime, DateTime>` (`v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)`) untuk `Konsultasi.TanggalPengajuan` dan `Konsultasi.WaktuCheckIn` (EF Core tidak memanggil converter untuk nilai `null`, atau gunakan `(DateTime?)null` bila memakai converter nullable agar bebas error expression tree) sehingga serialisasi JSON menyertakan akhiran `Z`. Jangan menyentuh `InitialCreate` maupun membuat migration baru.

#### BAGIAN B — Perbaikan Zona Waktu, GPS, dan Konektivitas Frontend (#6, #9, #11)
5. **[#6] Strict Zona Waktu Q-05 (`AcademicHybridApp/Services/CampusTimeHelper.cs`):**
   - Hapus fallback diam-diam ke `TimeZoneInfo.Local`. Ganti dengan `throw new TimeZoneNotFoundException("Zona waktu Asia/Jakarta atau SE Asia Standard Time tidak ditemukan.");`.

6. **[#9] Penanganan Izin Lokasi & Tombol Buka Pengaturan (`AcademicHybridApp/Services/LocationService.cs`, `AcademicHybridApp/Components/Pages/ModeMahasiswa/CheckIn.razor`):**
   - Pada `LocationService.cs`: evaluasi `Permissions.ShouldShowRationale<Permissions.LocationWhenInUse>()` **hanya** ketika status izin adalah `PermissionStatus.Denied` (jika `false`, set `IsPermissionDeniedPermanently = true`; jika `true`, set `IsPermissionDeniedPermanently = false` agar pengguna bisa meminta izin ulang). Untuk status `PermissionStatus.Restricted`, tetap set `IsPermissionDeniedPermanently = true`.
   - Pada `CheckIn.razor`, tampilkan tombol `"Buka Pengaturan"` yang memanggil `AppInfo.ShowSettingsUI()` ketika `IsPermissionDeniedPermanently` bernilai `true`, serta tombol `"Coba Lagi"` bila ditolak sementara.

7. **[#11] `ConnectivityService` Gabungan Perangkat + Status API (`AcademicHybridApp/Services/ConnectivityService.cs`, `ApiServiceBase.cs`, `DosenService.cs`, `MahasiswaService.cs`, `JadwalKonsultasiService.cs`, `KonsultasiService.cs`, `MauiProgram.cs`, `Components/Shared/ConnectivityIndicator.razor`):**
   - Buat `ConnectivityService` (Singleton) yang memiliki `event Action? OnChange` serta menggabungkan status internet perangkat (`Connectivity.Current.NetworkAccess == NetworkAccess.Internet`) dengan status keterjangkauan API.
   - Pusatkan pelaporan status API di dalam `GetDataAsync`, `ExecuteAsync`, dan `ExecuteWithResultAsync` pada `ApiServiceBase.cs`: hanya kegagalan dengan `IsNetworkError == true` (bukan error HTTP `4xx` maupun pembatalan oleh pengguna) yang menandai API tidak terjangkau; status gagal tersebut langsung direset kembali saat ada request API yang sukses.
   - Seragamkan konstruktor menjadi `ApiServiceBase(HttpClient http, ConnectivityService connectivity)` dan perbarui keempat service turunannya (`DosenService`, `MahasiswaService`, `JadwalKonsultasiService`, `KonsultasiService`) untuk meneruskannya, lalu daftarkan `ConnectivityService` di `MauiProgram.cs`.
   - Pada `ConnectivityIndicator.razor` (implementasikan `IDisposable`), petakan kondisi status menjadi tepat 3 label berikut:
     - Perangkat tidak memiliki akses internet → `"Offline"`
     - Perangkat online, tetapi request API terakhir gagal karena error jaringan → `"Offline (server tidak terjangkau)"`
     - Selain itu → `"Online"`
     Render ulang melalui `InvokeAsync(StateHasChanged)` saat `OnChange` dipicu, dan lepas langganan `OnChange` di `Dispose()`.

#### Verifikasi Wa
  - Changed files: no file changes
