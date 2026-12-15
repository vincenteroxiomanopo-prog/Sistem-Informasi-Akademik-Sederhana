using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using AcademicApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Controllers;

[ApiController]
public class JadwalKonsultasiController : ControllerBase
{
    private readonly AcademicDbContext _context;
    private readonly TimeProvider _timeProvider;

    public JadwalKonsultasiController(AcademicDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    private IQueryable<JadwalKonsultasiResponseDto> QueryResponse()
    {
        return _context.JadwalKonsultasi
            .OrderBy(j => j.Tanggal)
            .ThenBy(j => j.JamMulai)
            .Select(j => new JadwalKonsultasiResponseDto
            {
                JadwalKonsultasiId = j.JadwalKonsultasiId,
                DosenId = j.DosenId,
                NamaDosen = j.Dosen!.NamaDosen,
                Tanggal = j.Tanggal,
                JamMulai = j.JamMulai,
                JamSelesai = j.JamSelesai,
                Metode = j.Metode,
                Lokasi = j.Lokasi,
                Keterangan = j.Keterangan,
                StatusJadwal = j.StatusJadwal
            });
    }

    [HttpGet("/api/jadwal-konsultasi")]
    public async Task<ActionResult<IEnumerable<JadwalKonsultasiResponseDto>>> GetAllJadwal()
    {
        return Ok(await QueryResponse().ToListAsync());
    }

    [HttpGet("/api/jadwal-konsultasi/{id:int}")]
    public async Task<ActionResult<JadwalKonsultasiResponseDto>> GetJadwalById(int id)
    {
        var jadwal = await QueryResponse().FirstOrDefaultAsync(j => j.JadwalKonsultasiId == id);
        if (jadwal is null)
        {
            return NotFound(new { message = "Jadwal konsultasi tidak ditemukan." });
        }

        return Ok(jadwal);
    }

    [HttpGet("/api/dosen/{dosenId:int}/jadwal-konsultasi")]
    public async Task<ActionResult<IEnumerable<JadwalKonsultasiResponseDto>>> GetJadwalByDosen(int dosenId)
    {
        if (!await _context.Dosen.AnyAsync(d => d.DosenId == dosenId))
        {
            return NotFound(new { message = "Data dosen tidak ditemukan." });
        }

        var list = await QueryResponse()
            .Where(j => j.DosenId == dosenId)
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("/api/dosen/{dosenId:int}/jadwal-konsultasi/tersedia")]
    public async Task<ActionResult<IEnumerable<JadwalKonsultasiResponseDto>>> GetJadwalTersediaByDosen(int dosenId)
    {
        if (!await _context.Dosen.AnyAsync(d => d.DosenId == dosenId))
        {
            return NotFound(new { message = "Data dosen tidak ditemukan." });
        }

        var candidates = await QueryResponse()
            .Where(j => j.DosenId == dosenId && j.StatusJadwal == KonstantaPerwalian.StatusJadwal.Tersedia)
            .ToListAsync();

        var tersedia = candidates
            .Where(j => !KonsultasiRules.IsScheduleInPast(j.Tanggal, j.JamMulai, _timeProvider))
            .ToList();

        return Ok(tersedia);
    }

    [HttpPost("/api/jadwal-konsultasi")]
    public async Task<ActionResult<JadwalKonsultasiResponseDto>> PostJadwal(JadwalKonsultasiRequestDto request)
    {
        if (!await _context.Dosen.AnyAsync(d => d.DosenId == request.DosenId))
        {
            return BadRequest(new { message = "Dosen tidak ditemukan. Pilih dosen yang tersedia." });
        }

        if (KonsultasiRules.IsScheduleInPast(request.Tanggal, request.JamMulai, _timeProvider))
        {
            return BadRequest(new { message = "Jadwal tidak boleh dibuat pada waktu yang sudah lewat." });
        }

        var jadwal = new JadwalKonsultasi
        {
            DosenId = request.DosenId,
            Tanggal = request.Tanggal,
            JamMulai = request.JamMulai,
            JamSelesai = request.JamSelesai,
            Metode = request.Metode,
            Lokasi = request.Lokasi.Trim(),
            Keterangan = string.IsNullOrWhiteSpace(request.Keterangan) ? null : request.Keterangan.Trim(),
            StatusJadwal = KonstantaPerwalian.StatusJadwal.Tersedia
        };

        _context.JadwalKonsultasi.Add(jadwal);
        await _context.SaveChangesAsync();

        var response = await QueryResponse().FirstAsync(j => j.JadwalKonsultasiId == jadwal.JadwalKonsultasiId);
        return CreatedAtAction(nameof(GetJadwalById), new { id = jadwal.JadwalKonsultasiId }, response);
    }

    [HttpPut("/api/jadwal-konsultasi/{id:int}")]
    public async Task<IActionResult> PutJadwal(int id, JadwalKonsultasiRequestDto request)
    {
        var jadwal = await _context.JadwalKonsultasi.FindAsync(id);
        if (jadwal is null)
        {
            return NotFound(new { message = "Jadwal konsultasi tidak ditemukan." });
        }

        if (jadwal.DosenId != request.DosenId)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Anda hanya dapat mengubah jadwal milik sendiri." });
        }

        var hasActiveKonsultasi = await _context.Konsultasi.AnyAsync(k =>
            k.JadwalKonsultasiId == id &&
            (k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Diajukan ||
             k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Disetujui ||
             k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Selesai));

        if (hasActiveKonsultasi)
        {
            return Conflict(new { message = "Jadwal sudah dipilih mahasiswa dan tidak dapat diubah." });
        }

        var targetStatus = jadwal.StatusJadwal;
        if (!string.IsNullOrWhiteSpace(request.StatusJadwal))
        {
            if (request.StatusJadwal != KonstantaPerwalian.StatusJadwal.Tersedia &&
                request.StatusJadwal != KonstantaPerwalian.StatusJadwal.Dibatalkan)
            {
                return BadRequest(new { message = "Status jadwal hanya dapat diatur ke Tersedia atau Dibatalkan." });
            }

            targetStatus = request.StatusJadwal;
        }

        if (KonsultasiRules.IsScheduleInPast(request.Tanggal, request.JamMulai, _timeProvider))
        {
            return BadRequest(new { message = "Jadwal tidak boleh diatur pada waktu yang sudah lewat." });
        }

        jadwal.Tanggal = request.Tanggal;
        jadwal.JamMulai = request.JamMulai;
        jadwal.JamSelesai = request.JamSelesai;
        jadwal.Metode = request.Metode;
        jadwal.Lokasi = request.Lokasi.Trim();
        jadwal.Keterangan = string.IsNullOrWhiteSpace(request.Keterangan) ? null : request.Keterangan.Trim();
        jadwal.StatusJadwal = targetStatus;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("/api/jadwal-konsultasi/{id:int}")]
    public async Task<IActionResult> DeleteJadwal(int id)
    {
        var jadwal = await _context.JadwalKonsultasi.FindAsync(id);
        if (jadwal is null)
        {
            return NotFound(new { message = "Jadwal konsultasi tidak ditemukan." });
        }

        if (await _context.Konsultasi.AnyAsync(k => k.JadwalKonsultasiId == id))
        {
            return Conflict(new { message = "Jadwal sudah digunakan dan tidak dapat dihapus." });
        }

        _context.JadwalKonsultasi.Remove(jadwal);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
