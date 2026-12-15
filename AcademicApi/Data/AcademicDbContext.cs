using AcademicApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AcademicApi.Data;

public class AcademicDbContext : DbContext
{
    public AcademicDbContext(DbContextOptions<AcademicDbContext> options) : base(options)
    {
    }

    //DbSet = 1 tabel
    public DbSet<Dosen> Dosen => Set<Dosen>();
    public DbSet<Mahasiswa> Mahasiswa => Set<Mahasiswa>();
    public DbSet<JadwalKonsultasi> JadwalKonsultasi => Set<JadwalKonsultasi>();
    public DbSet<Konsultasi> Konsultasi => Set<Konsultasi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dosen>(e =>
        {
            e.Property(d => d.Nidn).IsRequired().HasMaxLength(20);
            e.Property(d => d.NamaDosen).IsRequired().HasMaxLength(100);
            e.Property(d => d.Email).IsRequired().HasMaxLength(100);
            e.Property(d => d.Prodi).IsRequired().HasMaxLength(100);
            e.HasIndex(d => d.Nidn).IsUnique(); 
        });

        modelBuilder.Entity<Mahasiswa>(e =>
        {
            e.Property(m => m.Nim).IsRequired().HasMaxLength(20);
            e.Property(m => m.NamaMahasiswa).IsRequired().HasMaxLength(100);
            e.Property(m => m.Email).IsRequired().HasMaxLength(100);
            e.HasIndex(m => m.Nim).IsUnique();   

            e.HasOne(m => m.Dosen)
             .WithMany(d => d.DaftarMahasiswa)
             .HasForeignKey(m => m.DosenId)
             .OnDelete(DeleteBehavior.Restrict);
        });
        // Data awal dosen & mahasiswa
        modelBuilder.Entity<Dosen>().HasData(
            new Dosen { DosenId = 1, Nidn = "0512345678", NamaDosen = "Dr. Anita Wijaya", Email = "anita@kampus.ac.id", Prodi = "Sistem Informasi" },
            new Dosen { DosenId = 2, Nidn = "0523456789", NamaDosen = "Budi Hartono, M.Kom.", Email = "budi.hartono@kampus.ac.id", Prodi = "Informatika" },
            new Dosen { DosenId = 3, Nidn = "0534567890", NamaDosen = "Citra Lestari, M.T.", Email = "citra.lestari@kampus.ac.id", Prodi = "Sistem Informasi" }
        );

        modelBuilder.Entity<Mahasiswa>().HasData(
            new Mahasiswa { MahasiswaId = 1, Nim = "72230001", NamaMahasiswa = "Budi Santoso", Email = "budi@student.kampus.ac.id", Angkatan = 2023, DosenId = 1 },
            new Mahasiswa { MahasiswaId = 2, Nim = "72230002", NamaMahasiswa = "Sari Wulandari", Email = "sari@student.kampus.ac.id", Angkatan = 2023, DosenId = 1 },
            new Mahasiswa { MahasiswaId = 3, Nim = "72240001", NamaMahasiswa = "Dimas Prasetyo", Email = "dimas@student.kampus.ac.id", Angkatan = 2024, DosenId = 2 },
            new Mahasiswa { MahasiswaId = 4, Nim = "72240002", NamaMahasiswa = "Putri Maharani", Email = "putri@student.kampus.ac.id", Angkatan = 2024, DosenId = 2 },
            new Mahasiswa { MahasiswaId = 5, Nim = "72220001", NamaMahasiswa = "Rizky Ananda", Email = "rizky@student.kampus.ac.id", Angkatan = 2022, DosenId = 2 }
        );

        modelBuilder.Entity<JadwalKonsultasi>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_JadwalKonsultasi_Jam", "\"JamSelesai\" > \"JamMulai\"");
                t.HasCheckConstraint("CK_JadwalKonsultasi_Metode", "\"Metode\" IN ('TatapMuka', 'Online')");
                t.HasCheckConstraint("CK_JadwalKonsultasi_StatusJadwal", "\"StatusJadwal\" IN ('Tersedia', 'Dipesan', 'Dibatalkan')");
            });

            e.Property(j => j.Metode).IsRequired().HasMaxLength(20);
            e.Property(j => j.Lokasi).IsRequired().HasMaxLength(200);
            e.Property(j => j.Keterangan).HasMaxLength(300);
            e.Property(j => j.StatusJadwal).IsRequired().HasMaxLength(20)
                .HasDefaultValue(KonstantaPerwalian.StatusJadwal.Tersedia);

            e.HasIndex(j => new { j.DosenId, j.Tanggal, j.JamMulai });

            e.HasOne(j => j.Dosen)
             .WithMany(d => d.DaftarJadwal)
             .HasForeignKey(j => j.DosenId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Konsultasi>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Konsultasi_Status", "\"StatusKonsultasi\" IN ('Diajukan', 'Disetujui', 'Ditolak', 'Selesai', 'Dibatalkan')");
                t.HasCheckConstraint("CK_Konsultasi_Latitude", "\"LatitudeCheckIn\" IS NULL OR (\"LatitudeCheckIn\" >= -90 AND \"LatitudeCheckIn\" <= 90)");
                t.HasCheckConstraint("CK_Konsultasi_Longitude", "\"LongitudeCheckIn\" IS NULL OR (\"LongitudeCheckIn\" >= -180 AND \"LongitudeCheckIn\" <= 180)");
                t.HasCheckConstraint("CK_Konsultasi_Akurasi", "\"AkurasiLokasi\" IS NULL OR \"AkurasiLokasi\" > 0");
            });

            e.Property(k => k.Topik).IsRequired().HasMaxLength(150);
            e.Property(k => k.Deskripsi).IsRequired().HasMaxLength(1000);
            e.Property(k => k.StatusKonsultasi).IsRequired().HasMaxLength(20)
                .HasDefaultValue(KonstantaPerwalian.StatusKonsultasi.Diajukan);
            e.Property(k => k.AlasanPenolakan).HasMaxLength(500);
            e.Property(k => k.CatatanDosen).HasMaxLength(1000);

            var utcDateTimeConverter = new ValueConverter<DateTime, DateTime>(
                v => v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(k => k.TanggalPengajuan).HasConversion(utcDateTimeConverter);
            e.Property(k => k.WaktuCheckIn).HasConversion(utcDateTimeConverter);

            e.HasIndex(k => new { k.MahasiswaId, k.JadwalKonsultasiId }).IsUnique();
            e.HasIndex(k => k.JadwalKonsultasiId).IsUnique()
                .HasFilter("\"StatusKonsultasi\" IN ('Diajukan', 'Disetujui', 'Selesai')");
            e.HasIndex(k => new { k.MahasiswaId, k.StatusKonsultasi });

            e.HasOne(k => k.JadwalKonsultasi)
             .WithMany(j => j.DaftarKonsultasi)
             .HasForeignKey(k => k.JadwalKonsultasiId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(k => k.Mahasiswa)
             .WithMany(m => m.DaftarKonsultasi)
             .HasForeignKey(k => k.MahasiswaId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}