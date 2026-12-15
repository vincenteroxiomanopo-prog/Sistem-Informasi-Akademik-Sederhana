using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class JadwalKonsultasiModel
{
    public int JadwalKonsultasiId { get; set; }
    public int DosenId { get; set; }
    public string NamaDosen { get; set; } = string.Empty;
    public DateOnly Tanggal { get; set; }
    public TimeOnly JamMulai { get; set; }
    public TimeOnly JamSelesai { get; set; }
    public string Metode { get; set; } = string.Empty;
    public string Lokasi { get; set; } = string.Empty;
    public string? Keterangan { get; set; }
    public string StatusJadwal { get; set; } = string.Empty;
}

public class JadwalKonsultasiRequestModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib dipilih.")]
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Tanggal wajib diisi.")]
    public DateOnly Tanggal { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Jam mulai wajib diisi.")]
    public TimeOnly JamMulai { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Jam selesai wajib diisi.")]
    public TimeOnly JamSelesai { get; set; } = new(10, 0);

    [Required(ErrorMessage = "Metode konsultasi wajib dipilih.")]
    [RegularExpression("^(TatapMuka|Online)$", ErrorMessage = "Metode harus TatapMuka atau Online.")]
    public string Metode { get; set; } = "TatapMuka";

    [Required(ErrorMessage = "Lokasi atau tautan wajib diisi.")]
    [StringLength(200, ErrorMessage = "Lokasi maksimal 200 karakter.")]
    public string Lokasi { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Keterangan maksimal 300 karakter.")]
    public string? Keterangan { get; set; }

    public string? StatusJadwal { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (JamSelesai <= JamMulai)
        {
            yield return new ValidationResult(
                "Jam selesai harus lebih besar dari jam mulai.",
                [nameof(JamSelesai)]);
        }
    }
}
