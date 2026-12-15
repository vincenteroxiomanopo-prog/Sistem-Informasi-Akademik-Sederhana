using System.ComponentModel.DataAnnotations;
using AcademicApi.Models;

namespace AcademicApi.DTOs;

public class JadwalKonsultasiRequestDto : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib dipilih.")]
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Tanggal wajib diisi.")]
    public DateOnly Tanggal { get; set; }

    [Required(ErrorMessage = "Jam mulai wajib diisi.")]
    public TimeOnly JamMulai { get; set; }

    [Required(ErrorMessage = "Jam selesai wajib diisi.")]
    public TimeOnly JamSelesai { get; set; }

    [Required(ErrorMessage = "Metode konsultasi wajib dipilih.")]
    [RegularExpression($"^({KonstantaPerwalian.MetodeKonsultasi.TatapMuka}|{KonstantaPerwalian.MetodeKonsultasi.Online})$",
        ErrorMessage = "Metode harus TatapMuka atau Online.")]
    public string Metode { get; set; } = KonstantaPerwalian.MetodeKonsultasi.TatapMuka;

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
