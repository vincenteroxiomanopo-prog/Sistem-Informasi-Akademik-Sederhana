namespace AcademicApi.Models;

public class Konsultasi
{
    public int KonsultasiId { get; set; }
    public int JadwalKonsultasiId { get; set; }
    public JadwalKonsultasi? JadwalKonsultasi { get; set; }

    public int MahasiswaId { get; set; }
    public Mahasiswa? Mahasiswa { get; set; }

    public string Topik { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public DateTime TanggalPengajuan { get; set; }
    public string StatusKonsultasi { get; set; } = KonstantaPerwalian.StatusKonsultasi.Diajukan;

    public string? AlasanPenolakan { get; set; }
    public string? CatatanDosen { get; set; }

    public DateTime? WaktuCheckIn { get; set; }
    public double? LatitudeCheckIn { get; set; }
    public double? LongitudeCheckIn { get; set; }
    public double? AkurasiLokasi { get; set; }
}
