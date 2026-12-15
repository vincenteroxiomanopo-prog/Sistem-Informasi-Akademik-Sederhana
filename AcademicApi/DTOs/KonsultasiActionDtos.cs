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
    public DateTimeOffset? WaktuCheckIn { get; set; }

    [Required(ErrorMessage = "Latitude wajib diisi.")]
    [Range(-90, 90, ErrorMessage = "Latitude harus berada di antara -90 dan 90.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Longitude wajib diisi.")]
    [Range(-180, 180, ErrorMessage = "Longitude harus berada di antara -180 dan 180.")]
    public double? Longitude { get; set; }

    public double? AkurasiLokasi { get; set; }
}
