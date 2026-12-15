using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class KonsultasiModel
{
    public int KonsultasiId { get; set; }
    public int JadwalKonsultasiId { get; set; }
    public int MahasiswaId { get; set; }
    public string Nim { get; set; } = string.Empty;
    public string NamaMahasiswa { get; set; } = string.Empty;
    public int DosenId { get; set; }
    public string NamaDosen { get; set; } = string.Empty;
    public DateOnly Tanggal { get; set; }
    public TimeOnly JamMulai { get; set; }
    public TimeOnly JamSelesai { get; set; }
    public string Metode { get; set; } = string.Empty;
    public string Lokasi { get; set; } = string.Empty;
    public string Topik { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public DateTime TanggalPengajuan { get; set; }
    public string StatusKonsultasi { get; set; } = string.Empty;
    public string? AlasanPenolakan { get; set; }
    public string? CatatanDosen { get; set; }
    public DateTime? WaktuCheckIn { get; set; }
    public double? LatitudeCheckIn { get; set; }
    public double? LongitudeCheckIn { get; set; }
    public double? AkurasiLokasi { get; set; }
}

public class KonsultasiCreateRequestModel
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

public class KonsultasiUpdateRequestModel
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

public class SetujuiRequestModel
{
    public int DosenId { get; set; }
}

public class TolakRequestModel
{
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Alasan penolakan wajib diisi.")]
    [StringLength(500, ErrorMessage = "Alasan penolakan maksimal 500 karakter.")]
    public string AlasanPenolakan { get; set; } = string.Empty;
}

public class SelesaikanRequestModel
{
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Catatan dosen wajib diisi.")]
    [StringLength(1000, ErrorMessage = "Catatan dosen maksimal 1000 karakter.")]
    public string CatatanDosen { get; set; } = string.Empty;
}

public class BatalkanRequestModel
{
    public int MahasiswaId { get; set; }
}

public class CheckInRequestModel
{
    public DateTimeOffset WaktuCheckIn { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AkurasiLokasi { get; set; }
}
