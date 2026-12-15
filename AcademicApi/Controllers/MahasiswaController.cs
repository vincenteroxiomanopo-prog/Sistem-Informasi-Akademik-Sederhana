using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class MahasiswaController : ControllerBase
{
    private readonly AcademicDbContext _context;

    public MahasiswaController(AcademicDbContext context)
    {
        _context = context;
    }

    // Query dasar yang dipakai ulang: mengubah Mahasiswa menjadi DTO
    // beserta nama dosen wali (tanpa perulangan objek JSON).
    private IQueryable<MahasiswaResponseDto> QueryResponse()
    {
        return _context.Mahasiswa
            .OrderBy(m => m.MahasiswaId)
            .Select(m => new MahasiswaResponseDto
            {
                MahasiswaId = m.MahasiswaId,
                Nim = m.Nim,
                NamaMahasiswa = m.NamaMahasiswa,
                Email = m.Email,
                Angkatan = m.Angkatan,
                DosenId = m.DosenId,
                NamaDosenWali = m.Dosen!.NamaDosen
            });
    }

    // GET: api/mahasiswa
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MahasiswaResponseDto>>> GetMahasiswa(
        [FromQuery] string? cari,
        [FromQuery] string? urut,
        [FromQuery] bool desc = false)
    {
        var query = QueryResponse();

        if (!string.IsNullOrWhiteSpace(cari))
        {
            var pola = $"%{cari.Trim()}%";
            query = query.Where(r =>
                EF.Functions.Like(r.Nim, pola) ||
                EF.Functions.Like(r.NamaMahasiswa, pola));
        }

        // Urutan: nim, nama, atau angkatan.
        query = urut?.ToLower() switch
        {
            "nim" => desc ? query.OrderByDescending(r => r.Nim) : query.OrderBy(r => r.Nim),
            "nama" => desc ? query.OrderByDescending(r => r.NamaMahasiswa) : query.OrderBy(r => r.NamaMahasiswa),
            "angkatan" => desc ? query.OrderByDescending(r => r.Angkatan) : query.OrderBy(r => r.Angkatan),
            _ => query
        };

        return Ok(await query.ToListAsync());
    }

    // GET: api/mahasiswa/5
    [HttpGet("{id}")]
    public async Task<ActionResult<MahasiswaResponseDto>> GetMahasiswaById(int id)
    {
        var response = await QueryResponse().FirstOrDefaultAsync(r => r.MahasiswaId == id);

        if (response == null)
        {
            return NotFound(new { message = "Data mahasiswa tidak ditemukan." });
        }

        return Ok(response);
    }

    // POST: api/mahasiswa
    [HttpPost]
    public async Task<ActionResult<MahasiswaResponseDto>> PostMahasiswa(MahasiswaRequestDto request)
    {
        // DosenId = dosen yang ada
        if (!await _context.Dosen.AnyAsync(d => d.DosenId == request.DosenId))
        {
            return BadRequest(new { message = "Dosen wali tidak ditemukan. Pilih dosen wali yang tersedia." });
        }

        // NIM unik
        if (await _context.Mahasiswa.AnyAsync(m => m.Nim == request.Nim))
        {
            return Conflict(new { message = "NIM sudah terdaftar." });
        }

        var mahasiswa = new Mahasiswa
        {
            Nim = request.Nim,
            NamaMahasiswa = request.NamaMahasiswa,
            Email = request.Email,
            Angkatan = request.Angkatan,
            DosenId = request.DosenId
        };

        _context.Mahasiswa.Add(mahasiswa);
        await _context.SaveChangesAsync();

        var response = await QueryResponse().FirstAsync(r => r.MahasiswaId == mahasiswa.MahasiswaId);

        return CreatedAtAction(nameof(GetMahasiswaById), new { id = mahasiswa.MahasiswaId }, response);
    }

    // PUT: api/mahasiswa/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutMahasiswa(int id, MahasiswaRequestDto request)
    {
        var mahasiswa = await _context.Mahasiswa.FindAsync(id);
        if (mahasiswa == null)
        {
            return NotFound(new { message = "Data mahasiswa tidak ditemukan." });
        }

        if (await _context.Konsultasi.AnyAsync(k => k.MahasiswaId == id))
        {
            return Conflict(new { message = "Mahasiswa tidak dapat dihapus karena memiliki riwayat konsultasi." });
        }

        if (!await _context.Dosen.AnyAsync(d => d.DosenId == request.DosenId))
        {
            return BadRequest(new { message = "Dosen wali tidak ditemukan. Pilih dosen wali yang tersedia." });
        }

        // NIM unik
        if (await _context.Mahasiswa.AnyAsync(m => m.Nim == request.Nim && m.MahasiswaId != id))
        {
            return Conflict(new { message = "NIM sudah terdaftar pada mahasiswa lain." });
        }

        if (mahasiswa.DosenId != request.DosenId &&
            await _context.Konsultasi.AnyAsync(k =>
                k.MahasiswaId == id &&
                (k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Diajukan ||
                 k.StatusKonsultasi == KonstantaPerwalian.StatusKonsultasi.Disetujui)))
        {
            return Conflict(new { message = "Dosen wali tidak dapat diubah karena mahasiswa masih memiliki konsultasi aktif." });
        }

        mahasiswa.Nim = request.Nim;
        mahasiswa.NamaMahasiswa = request.NamaMahasiswa;
        mahasiswa.Email = request.Email;
        mahasiswa.Angkatan = request.Angkatan;
        mahasiswa.DosenId = request.DosenId;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/mahasiswa/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteMahasiswa(int id)
    {
        var mahasiswa = await _context.Mahasiswa.FindAsync(id);
        if (mahasiswa == null)
        {
            return NotFound(new { message = "Data mahasiswa tidak ditemukan." });
        }

        if (await _context.Konsultasi.AnyAsync(k => k.MahasiswaId == id))
        {
            return Conflict(new { message = "Mahasiswa tidak dapat dihapus karena memiliki riwayat konsultasi." });
        }

        _context.Mahasiswa.Remove(mahasiswa);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}