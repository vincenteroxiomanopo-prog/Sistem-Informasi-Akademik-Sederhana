using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs;

public class KonsultasiCreateRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Jadwal konsultasi wajib dipilih.")]
    public int JadwalKonsultasiId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mahasiswa wajib dipilih.")]
    public int MahasiswaId { get; set; }

    [Required(ErrorMessage = "Topik konsultasi wajib diisi.")]
    [StringLength(150, ErrorMessage = "Topik maksimal 150 karakter.")]
    public string Topik { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deskripsi permasalahan wajib diisi.")]
    [StringLength(1000, ErrorMessage = "Deskripsi maksimal 1000 karakter.")]
    public string Deskripsi { get; set; } = string.Empty;
}

public class KonsultasiUpdateRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Mahasiswa wajib dipilih.")]
    public int MahasiswaId { get; set; }

    [Required(ErrorMessage = "Topik konsultasi wajib diisi.")]
    [StringLength(150, ErrorMessage = "Topik maksimal 150 karakter.")]
    public string Topik { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deskripsi permasalahan wajib diisi.")]
    [StringLength(1000, ErrorMessage = "Deskripsi maksimal 1000 karakter.")]
    public string Deskripsi { get; set; } = string.Empty;
}
