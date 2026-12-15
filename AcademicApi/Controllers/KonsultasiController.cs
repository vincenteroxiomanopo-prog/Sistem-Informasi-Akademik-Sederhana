using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using AcademicApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Controllers;

[ApiController]
public class KonsultasiController : ControllerBase
{
    private readonly AcademicDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<KonsultasiController> _logger;

    public KonsultasiController(
        AcademicDbContext context,
        TimeProvider timeProvider,
        IConfiguration configuration,
        ILogger<KonsultasiController> logger)
    {
        _context = context;
        _timeProvider = timeProvider;
        _configuration = configuration;
        _logger = logger;
    }

    private IQueryable<KonsultasiResponseDto> QueryResponse()
    {
        return _context.Konsultasi
            .OrderByDescending(k => k.TanggalPengajuan)
            .Select(k => new KonsultasiResponseDto
            {
                KonsultasiId = k.KonsultasiId,
                JadwalKonsultasiId = k.JadwalKonsultasiId,
                MahasiswaId = k.MahasiswaId,
                Nim = k.Mahasiswa!.Nim,
                NamaMahasiswa = k.Mahasiswa.NamaMahasiswa,
                DosenId = k.JadwalKonsultasi!.DosenId,
                NamaDosen = k.JadwalKonsultasi.Dosen!.NamaDosen,
                Tanggal = k.JadwalKonsultasi.Tanggal,
                JamMulai = k.JadwalKonsultasi.JamMulai,
                JamSelesai = k.JadwalKonsultasi.JamSelesai,
                Metode = k.JadwalKonsultasi.Metode,
                Lokasi = k.JadwalKonsultasi.Lokasi,
                Topik = k.Topik,
                Deskripsi = k.Deskripsi,
                TanggalPengajuan = k.TanggalPengajuan,
                StatusKonsultasi = k.StatusKonsultasi,
                AlasanPenolakan = k.AlasanPenolakan,
                CatatanDosen = k.CatatanDosen,
                WaktuCheckIn = k.WaktuCheckIn,
                LatitudeCheckIn = k.LatitudeCheckIn,
                LongitudeCheckIn = k.LongitudeCheckIn,
                AkurasiLokasi = k.AkurasiLokasi
            });
    }

    [HttpGet("/api/konsultasi/{id:int}")]
    public async Task<ActionResult<KonsultasiResponseDto>> GetKonsultasiById(int id)
    {
        var konsultasi = await QueryResponse().FirstOrDefaultAsync(k => k.KonsultasiId == id);
        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        return Ok(konsultasi);
    }

    [HttpGet("/api/mahasiswa/{mahasiswaId:int}/konsultasi")]
    public async Task<ActionResult<IEnumerable<KonsultasiResponseDto>>> GetKonsultasiByMahasiswa(int mahasiswaId)
    {
        if (!await _context.Mahasiswa.AnyAsync(m => m.MahasiswaId == mahasiswaId))
        {
            return NotFound(new { message = "Data mahasiswa tidak ditemukan." });
        }

        var list = await QueryResponse()
            .Where(k => k.MahasiswaId == mahasiswaId)
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("/api/dosen/{dosenId:int}/konsultasi")]
    public async Task<ActionResult<IEnumerable<KonsultasiResponseDto>>> GetKonsultasiByDosen(int dosenId)
    {
        if (!await _context.Dosen.AnyAsync(d => d.DosenId == dosenId))
        {
            return NotFound(new { message = "Data dosen tidak ditemukan." });
        }

        var list = await QueryResponse()
            .Where(k => k.DosenId == dosenId)
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost("/api/konsultasi")]
    public async Task<ActionResult<KonsultasiResponseDto>> PostKonsultasi(KonsultasiCreateRequestDto request)
    {
        var mahasiswa = await _context.Mahasiswa.FindAsync(request.MahasiswaId);
        if (mahasiswa is null)
        {
            return NotFound(new { message = "Data mahasiswa tidak ditemukan." });
        }

        var jadwal = await _context.JadwalKonsultasi.FindAsync(request.JadwalKonsultasiId);
        if (jadwal is null)
        {
            return NotFound(new { message = "Jadwal konsultasi tidak ditemukan." });
        }

        if (mahasiswa.DosenId != jadwal.DosenId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat memilih jadwal dosen wali." });
        }

        if (KonsultasiRules.IsScheduleInPast(jadwal.Tanggal, jadwal.JamMulai, _timeProvider))
        {
            return BadRequest(new { message = "Tidak dapat mengajukan konsultasi pada jadwal yang sudah lewat." });
        }

        if (await _context.Konsultasi.AnyAsync(k =>
                k.MahasiswaId == request.MahasiswaId &&
                k.JadwalKonsultasiId == request.JadwalKonsultasiId))
        {
            return Conflict(new { message = "Anda sudah pernah mengajukan konsultasi pada jadwal ini." });
        }

        var hasActiveSlot = await _context.Konsultasi.AnyAsync(k =>
            k.JadwalKonsultasiId == request.JadwalKonsultasiId &&
            (k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Diajukan ||
             k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Disetujui ||
             k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Selesai));

        if (hasActiveSlot)
        {
            return Conflict(new { message = "Jadwal ini sudah dipilih mahasiswa lain." });
        }

        if (jadwal.StatusJadwal != KonstantaPerwalian.StatusJadwal.Tersedia)
        {
            return Conflict(new { message = "Jadwal sudah tidak tersedia." });
        }

        var konsultasi = new Konsultasi
        {
            JadwalKonsultasiId = request.JadwalKonsultasiId,
            MahasiswaId = request.MahasiswaId,
            Topik = request.Topik.Trim(),
            Deskripsi = request.Deskripsi.Trim(),
            TanggalPengajuan = _timeProvider.GetUtcNow().UtcDateTime,
            StatusKonsultasi = KonstantaPerwalian.StatusKonsultasi.Diajukan
        };

        jadwal.StatusJadwal = KonstantaPerwalian.StatusJadwal.Dipesan;
        _context.Konsultasi.Add(konsultasi);

        const int maxBusyRetries = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _context.SaveChangesAsync();
                break;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqliteEx)
            {
                if (sqliteEx.SqliteErrorCode == 19 && sqliteEx.SqliteExtendedErrorCode == 2067)
                {
                    _context.ChangeTracker.Clear();

                    if (await _context.Konsultasi.AnyAsync(k =>
                            k.MahasiswaId == request.MahasiswaId &&
                            k.JadwalKonsultasiId == request.JadwalKonsultasiId))
                    {
                        return Conflict(new { message = "Anda sudah pernah mengajukan konsultasi pada jadwal ini." });
                    }

                    if (await _context.Konsultasi.AnyAsync(k =>
                            k.JadwalKonsultasiId == request.JadwalKonsultasiId &&
                            (k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Diajukan ||
                             k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Disetujui ||
                             k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Selesai)))
                    {
                        return Conflict(new { message = "Jadwal ini sudah dipilih mahasiswa lain." });
                    }

                    throw;
                }

                if (sqliteEx.SqliteErrorCode is 5 or 6) // SQLITE_BUSY or SQLITE_LOCKED
                {
                    if (attempt < maxBusyRetries)
                    {
                        await Task.Delay(30 * attempt);
                        continue;
                    }

                    _logger.LogWarning(ex,
                        "Database SQLite sibuk/terkunci saat pengajuan konsultasi JadwalId={JadwalId}, MahasiswaId={MahasiswaId}.",
                        request.JadwalKonsultasiId, request.MahasiswaId);

                    return StatusCode(StatusCodes.Status503ServiceUnavailable,
                        new { message = "Server sedang sibuk memproses permintaan. Silakan coba lagi." });
                }

                throw;
            }
        }

        var response = await QueryResponse().FirstAsync(k => k.KonsultasiId == konsultasi.KonsultasiId);
        return CreatedAtAction(nameof(GetKonsultasiById), new { id = konsultasi.KonsultasiId }, response);
    }

    [HttpPut("/api/konsultasi/{id:int}")]
    public async Task<IActionResult> PutKonsultasi(int id, KonsultasiUpdateRequestDto request)
    {
        var konsultasi = await _context.Konsultasi.FindAsync(id);
        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        if (konsultasi.MahasiswaId != request.MahasiswaId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat mengubah konsultasi milik sendiri." });
        }

        if (konsultasi.StatusKonsultasi != KonstantaPerwalian.StatusKonsultasi.Diajukan)
        {
            return Conflict(new { message = "Topik hanya dapat diubah ketika status masih Diajukan." });
        }

        konsultasi.Topik = request.Topik.Trim();
        konsultasi.Deskripsi = request.Deskripsi.Trim();

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("/api/konsultasi/{id:int}/setujui")]
    public async Task<IActionResult> SetujuiKonsultasi(int id, SetujuiRequestDto request)
    {
        var konsultasi = await _context.Konsultasi
            .Include(k => k.JadwalKonsultasi)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);

        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        if (konsultasi.JadwalKonsultasi!.DosenId != request.DosenId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat memproses konsultasi mahasiswa bimbingan Anda." });
        }

        if (!KonsultasiRules.CanTransition(konsultasi.StatusKonsultasi, KonstantaPerwalian.StatusKonsultasi.Disetujui))
        {
            return Conflict(new { message = $"Konsultasi berstatus {konsultasi.StatusKonsultasi} tidak dapat disetujui." });
        }

        konsultasi.StatusKonsultasi = KonstantaPerwalian.StatusKonsultasi.Disetujui;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("/api/konsultasi/{id:int}/tolak")]
    public async Task<IActionResult> TolakKonsultasi(int id, TolakRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.AlasanPenolakan))
        {
            return BadRequest(new { message = "Alasan penolakan wajib diisi." });
        }

        var konsultasi = await _context.Konsultasi
            .Include(k => k.JadwalKonsultasi)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);

        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        if (konsultasi.JadwalKonsultasi!.DosenId != request.DosenId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat memproses konsultasi mahasiswa bimbingan Anda." });
        }

        if (!KonsultasiRules.CanTransition(konsultasi.StatusKonsultasi, KonstantaPerwalian.StatusKonsultasi.Ditolak))
        {
            return Conflict(new { message = $"Konsultasi berstatus {konsultasi.StatusKonsultasi} tidak dapat ditolak." });
        }

        konsultasi.StatusKonsultasi = KonstantaPerwalian.StatusKonsultasi.Ditolak;
        konsultasi.AlasanPenolakan = request.AlasanPenolakan.Trim();
        konsultasi.JadwalKonsultasi.StatusJadwal = KonstantaPerwalian.StatusJadwal.Tersedia;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("/api/konsultasi/{id:int}/selesaikan")]
    public async Task<IActionResult> SelesaikanKonsultasi(int id, SelesaikanRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.CatatanDosen))
        {
            return BadRequest(new { message = "Catatan dosen wajib diisi." });
        }

        var konsultasi = await _context.Konsultasi
            .Include(k => k.JadwalKonsultasi)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);

        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        if (konsultasi.JadwalKonsultasi!.DosenId != request.DosenId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat memproses konsultasi mahasiswa bimbingan Anda." });
        }

        if (!KonsultasiRules.CanTransition(konsultasi.StatusKonsultasi, KonstantaPerwalian.StatusKonsultasi.Selesai))
        {
            return Conflict(new { message = $"Konsultasi berstatus {konsultasi.StatusKonsultasi} tidak dapat diselesaikan." });
        }

        konsultasi.StatusKonsultasi = KonstantaPerwalian.StatusKonsultasi.Selesai;
        konsultasi.CatatanDosen = request.CatatanDosen.Trim();

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("/api/konsultasi/{id:int}/batalkan")]
    public async Task<IActionResult> BatalkanKonsultasi(int id, BatalkanRequestDto request)
    {
        var konsultasi = await _context.Konsultasi
            .Include(k => k.JadwalKonsultasi)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);

        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        if (konsultasi.MahasiswaId != request.MahasiswaId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat membatalkan konsultasi milik sendiri." });
        }

        if (!KonsultasiRules.CanTransition(konsultasi.StatusKonsultasi, KonstantaPerwalian.StatusKonsultasi.Dibatalkan))
        {
            return Conflict(new { message = $"Konsultasi berstatus {konsultasi.StatusKonsultasi} tidak dapat dibatalkan." });
        }

        if (KonsultasiRules.IsScheduleInPast(
                konsultasi.JadwalKonsultasi!.Tanggal,
                konsultasi.JadwalKonsultasi.JamMulai,
                _timeProvider))
        {
            return Conflict(new { message = "Konsultasi yang sudah berlangsung atau lewat tidak dapat dibatalkan." });
        }

        konsultasi.StatusKonsultasi = KonstantaPerwalian.StatusKonsultasi.Dibatalkan;
        konsultasi.JadwalKonsultasi.StatusJadwal = KonstantaPerwalian.StatusJadwal.Tersedia;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("/api/konsultasi/{id:int}/check-in")]
    public async Task<ActionResult<KonsultasiResponseDto>> CheckInKonsultasi(int id, CheckInRequestDto request)
    {
        var konsultasi = await _context.Konsultasi
            .Include(k => k.JadwalKonsultasi)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);

        if (konsultasi is null)
        {
            return NotFound(new { message = "Data konsultasi tidak ditemukan." });
        }

        if (konsultasi.StatusKonsultasi != KonstantaPerwalian.StatusKonsultasi.Disetujui)
        {
            return Conflict(new { message = $"Check-in hanya dapat dilakukan pada konsultasi berstatus Disetujui (status saat ini: {konsultasi.StatusKonsultasi})." });
        }

        var jadwal = konsultasi.JadwalKonsultasi!;
        if (jadwal.Metode != KonstantaPerwalian.MetodeKonsultasi.TatapMuka)
        {
            return BadRequest(new { message = "Check-in hanya berlaku untuk konsultasi metode TatapMuka." });
        }

        if (konsultasi.WaktuCheckIn.HasValue)
        {
            return Conflict(new { message = "Check-in sudah pernah dilakukan untuk konsultasi ini." });
        }

        if (!double.IsFinite(request.Latitude) || request.Latitude < -90 || request.Latitude > 90)
        {
            return BadRequest(new { message = "Latitude harus berada di antara -90 dan 90." });
        }

        if (!double.IsFinite(request.Longitude) || request.Longitude < -180 || request.Longitude > 180)
        {
            return BadRequest(new { message = "Longitude harus berada di antara -180 dan 180." });
        }

        if (request.AkurasiLokasi.HasValue && (!double.IsFinite(request.AkurasiLokasi.Value) || request.AkurasiLokasi.Value <= 0))
        {
            return BadRequest(new { message = "Akurasi lokasi harus lebih besar dari 0." });
        }

        if (KonsultasiRules.IsCheckInTooFarInFuture(request.WaktuCheckIn, _timeProvider, maxFutureMinutes: 5))
        {
            return BadRequest(new { message = "Waktu check-in tidak boleh lebih dari 5 menit ke depan dari waktu server." });
        }

        var campusCheckInDate = DateOnly.FromDateTime(KonsultasiRules.ToCampusDateTime(request.WaktuCheckIn));
        if (campusCheckInDate != jadwal.Tanggal)
        {
            return BadRequest(new { message = "Tanggal check-in (WIB) harus sama dengan tanggal jadwal konsultasi." });
        }

        var menitSebelum = _configuration.GetValue("CheckIn:MenitSebelum", 30);
        var menitSesudah = _configuration.GetValue("CheckIn:MenitSesudah", 60);
        if (!KonsultasiRules.IsWithinCheckInWindow(jadwal.Tanggal, jadwal.JamMulai, request.WaktuCheckIn, menitSebelum, menitSesudah))
        {
            return BadRequest(new { message = $"Check-in hanya dapat dilakukan {menitSebelum} menit sebelum hingga {menitSesudah} menit sesudah jam mulai jadwal." });
        }

        konsultasi.WaktuCheckIn = request.WaktuCheckIn.UtcDateTime;
        konsultasi.LatitudeCheckIn = request.Latitude;
        konsultasi.LongitudeCheckIn = request.Longitude;
        konsultasi.AkurasiLokasi = request.AkurasiLokasi;

        await _context.SaveChangesAsync();

        var response = await QueryResponse().FirstAsync(k => k.KonsultasiId == konsultasi.KonsultasiId);
        return Ok(response);
    }
}
