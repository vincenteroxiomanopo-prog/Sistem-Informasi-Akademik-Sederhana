namespace AcademicApi.Models;

public class JadwalKonsultasi
{
    public int JadwalKonsultasiId { get; set; }
    public int DosenId { get; set; }
    public Dosen? Dosen { get; set; }

    public DateOnly Tanggal { get; set; }
    public TimeOnly JamMulai { get; set; }
    public TimeOnly JamSelesai { get; set; }
    public string Metode { get; set; } = KonstantaPerwalian.MetodeKonsultasi.TatapMuka;
    public string Lokasi { get; set; } = string.Empty;
    public string? Keterangan { get; set; }
    public string StatusJadwal { get; set; } = KonstantaPerwalian.StatusJadwal.Tersedia;

    // Relasi historis 1:N dengan pembatasan 1 konsultasi aktif melalui filtered unique index (Q-01)
    public List<Konsultasi> DaftarKonsultasi { get; set; } = new();
}
