# Sistem Perwalian Akademik Mobile

Project Akhir Semester Pemrograman Mobile 2026 oleh Vincente Roxio Manopo (NIM 72240690). Aplikasi ini mengembangkan sistem CRUD data dosen dan mahasiswa dari tahap UTS menjadi sistem perwalian akademik mobile menggunakan ASP.NET Core .NET 10 Web API (`AcademicApi`) dan .NET MAUI Blazor Hybrid (`AcademicHybridApp` dengan Bootstrap 5).

## Struktur Solution

- `AcademicSystem.slnx`: Berkas solution utama yang memuat proyek backend dan aplikasi mobile.
- `AcademicApi/`: Layanan REST API berbasis ASP.NET Core .NET 10, Entity Framework Core, dan SQLite (`AcademicApi/academic.db`).
- `AcademicHybridApp/`: Aplikasi client .NET MAUI Blazor Hybrid untuk Android dan Windows yang berkomunikasi dengan `AcademicApi` melalui HTTP/JSON (`http://10.0.2.2:5072/` pada Android Emulator dan `http://localhost:5072/` pada Windows).

## Prasyarat dan Cara Menjalankan

### Prasyarat

- .NET 10 SDK beserta workload `.NET MAUI` (`maui-android`).
- `dotnet-ef` CLI (`dotnet tool install --global dotnet-ef`).
- Android Emulator dengan target Android API 35.

### 1. Restore dan Migrasi Database

Jalankan perintah berikut dari root repository:

```powershell
dotnet restore AcademicApi/AcademicApi.csproj
dotnet ef database update --project AcademicApi
```

Perintah migrasi tersebut menerapkan `InitialCreate` dan `AddKonsultasiPerwalian` ke `AcademicApi/academic.db`, sekaligus mengisi data seed awal berupa 3 data dosen (`Dr. Anita Wijaya`, `Budi Hartono, M.Kom.`, `Citra Lestari, M.T.`) dan 5 data mahasiswa (`72230001`, `72230002`, `72240001`, `72240002`, `72220001`).

### 2. Menjalankan Backend (`AcademicApi`)

```powershell
dotnet run --project AcademicApi --launch-profile http
```

API berjalan pada port `5072` di host (`http://localhost:5072`). Dari Android Emulator, aplikasi mengakses host melalui `http://10.0.2.2:5072/`. Swagger UI tersedia di `http://localhost:5072/swagger` saat berjalan pada lingkungan `Development`.

### 3. Menjalankan Aplikasi Mobile (`AcademicHybridApp`)

Pastikan Android Emulator (API 35) sudah aktif, lalu jalankan:

```powershell
dotnet build AcademicHybridApp/AcademicHybridApp.csproj -t:Run -f net10.0-android
```

## Alur Penggunaan dan Mode Demo (`/pilih-pengguna`)

Aplikasi menyediakan halaman `/pilih-pengguna` sebagai Mode Demo untuk berpindah peran tanpa login. Identitas peran aktif disimpan secara lokal di `Preferences.Default` menggunakan kunci `ActiveUserType`, `ActiveDosenId`, dan `ActiveMahasiswaId`. Mekanisme ini ditujukan untuk simulasi peran akademik dan bukan sistem autentikasi keamanan.

1. **Petugas Akademik** (`/dosen`, `/mahasiswa`): Mengelola data master Dosen dan Mahasiswa (tambah, ubah, cari, urutkan, dan hapus). Penghapusan dosen yang masih menjadi dosen wali atau memiliki jadwal konsultasi ditolak dengan status `409 Conflict`. Penghapusan mahasiswa yang memiliki riwayat konsultasi juga ditolak dengan status `409 Conflict`.
2. **Mode Dosen** (`/dsn`): Mengelola jadwal konsultasi (`/dsn/jadwal`) dengan metode `TatapMuka` atau `Online`. Dosen memproses pengajuan mahasiswa (`/dsn/permohonan`) dengan menyetujui atau menolak (wajib mengisi alasan penolakan), serta menyelesaikan sesi konsultasi dengan mengisi catatan dosen.
3. **Mode Mahasiswa** (`/mhs`): Melihat jadwal yang tersedia dari dosen wali (`/mhs/jadwal`), mengajukan konsultasi (`/mhs/ajukan/{JadwalId}`), mengubah topik atau membatalkan pengajuan saat status masih memungkinkan (`/mhs/konsultasi`), dan melakukan check-in lokasi GPS (`/mhs/konsultasi/{Id}/check-in`).

## Pengaturan Lokasi GPS pada Android Emulator

Sebelum mengambil lokasi pada halaman Check-In, atur koordinat simulasi pada Android Emulator:

1. Buka panel **Extended Controls** dengan menekan tombol `...` pada bilah samping emulator.
2. Pilih menu **Location**.
3. Masukkan koordinat tujuan pada kolom **Latitude** dan **Longitude** (misalnya `-7.7858, 110.3783`).
4. Tekan tombol **Set Location**, lalu kembali ke halaman Check-In di aplikasi untuk mengambil koordinat GPS.

Aturan check-in pada server:
- Hanya berlaku untuk konsultasi dengan metode `TatapMuka` yang berstatus `Disetujui`.
- Hanya dapat dilakukan maksimal satu kali per konsultasi.
- Jendela waktu check-in adalah 30 menit sebelum hingga 60 menit sesudah jam mulai jadwal dalam zona waktu `Asia/Jakarta` (`SE Asia Standard Time`).

## Ringkasan Keputusan Desain (Q-01 s.d. Q-12)

- **Q-01 dan Q-04 (Relasi Jadwal dan Konsultasi):** `JadwalKonsultasi` memiliki relasi `1-N` historis terhadap `Konsultasi` dengan filtered unique index pada status `Diajukan`, `Disetujui`, dan `Selesai`. Saat pengajuan `Ditolak` atau `Dibatalkan`, status jadwal kembali menjadi `Tersedia` agar dapat dipilih mahasiswa lain, sedangkan pasangan `(MahasiswaId, JadwalKonsultasiId)` tetap unik.
- **Q-02, Q-06, dan Q-07 (Validasi Input):** `AlasanPenolakan` wajib diisi saat menolak pengajuan (maksimal 500 karakter). `CatatanDosen` wajib diisi saat menyelesaikan konsultasi (maksimal 1000 karakter). `AkurasiLokasi` bersifat opsional, namun nilainya harus lebih besar dari `0` jika tersedia.
- **Q-03 (Identitas Pelaku Mode Demo):** Identitas pelaku (`DosenId` atau `MahasiswaId`) dikirim pada payload mutasi untuk memvalidasi kepemilikan data di sisi server, kecuali pada payload check-in.
- **Q-05 dan Q-12 (Zona Waktu dan Clock Skew):** Server menggunakan `TimeProvider.System` dengan zona waktu kampus `Asia/Jakarta` (`SE Asia Standard Time`) untuk validasi jadwal dan check-in, menyimpan timestamp dalam UTC di SQLite, serta membatasi clock skew waktu check-in klien maksimal 5 menit ke depan dari waktu server.
- **Q-08 (Perubahan Dosen Wali):** `PUT /api/mahasiswa/{id}` menolak perubahan `DosenId` dengan status `409 Conflict` apabila mahasiswa masih memiliki konsultasi berstatus `Diajukan` atau `Disetujui`.
- **Q-09 s.d. Q-11 (Baseline, Profil API, dan Acuan Uji):** Proyek UTS digunakan sebagai baseline dengan profil API `http` (`10.0.2.2:5072` di emulator). Pengujian mengacu pada skenario regresi `R-01` s.d. `R-11` serta uji fitur `T10` s.d. `T20` dan `T26`.

## Batasan Rilis

- Seluruh transaksi pengajuan, persetujuan, dan check-in GPS berjalan secara daring (*real-time*) ke REST API untuk menjaga konsistensi ketersediaan slot jadwal dosen serta validasi waktu server (`Asia/Jakarta`).
- Aplikasi menyediakan indikator status konektivitas pada bilah atas (`Online`, `Offline (server tidak terjangkau)`, dan `Offline`) untuk memberi informasi langsung saat koneksi jaringan atau server terputus.
- Penyimpanan antrean transaksi lokal (SQLite client) berada di luar cakupan rilis ini.
