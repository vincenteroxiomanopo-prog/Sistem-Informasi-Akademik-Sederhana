using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs;

public class SetujuiRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib diisi.")]
    public int DosenId { get; set; }
}

public class TolakRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib diisi.")]
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Alasan penolakan wajib diisi.")]
    [StringLength(500, ErrorMessage = "Alasan penolakan maksimal 500 karakter.")]
    public string AlasanPenolakan { get; set; } = string.Empty;
}

public class SelesaikanRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib diisi.")]
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Catatan dosen wajib diisi.")]
    [StringLength(1000, ErrorMessage = "Catatan dosen maksimal 1000 karakter.")]
    public string CatatanDosen { get; set; } = string.Empty;
}

public class BatalkanRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Mahasiswa wajib diisi.")]
    public int MahasiswaId { get; set; }
}

public class CheckInRequestDto
{
    [Required(ErrorMessage = "Waktu check-in wajib diisi.")]
    public DateTimeOffset WaktuCheckIn { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double? AkurasiLokasi { get; set; }
}
