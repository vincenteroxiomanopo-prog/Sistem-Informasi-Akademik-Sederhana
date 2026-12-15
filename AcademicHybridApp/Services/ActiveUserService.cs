using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public static class UserRoleType
{
    public const string Petugas = "Petugas";
    public const string Dosen = "Dosen";
    public const string Mahasiswa = "Mahasiswa";
}

public class ActiveUserService
{
    private const string KeyUserType = "ActiveUserType";
    private const string KeyDosenId = "ActiveDosenId";
    private const string KeyMahasiswaId = "ActiveMahasiswaId";

    public event Action? OnChange;

    public string ActiveUserType => Preferences.Default.Get(KeyUserType, string.Empty);

    public int? ActiveDosenId
    {
        get
        {
            var val = Preferences.Default.Get(KeyDosenId, 0);
            return val > 0 ? val : null;
        }
    }

    public int? ActiveMahasiswaId
    {
        get
        {
            var val = Preferences.Default.Get(KeyMahasiswaId, 0);
            return val > 0 ? val : null;
        }
    }

    public bool HasActiveUser => ActiveUserType switch
    {
        UserRoleType.Petugas => true,
        UserRoleType.Dosen => ActiveDosenId.HasValue,
        UserRoleType.Mahasiswa => ActiveMahasiswaId.HasValue,
        _ => false
    };

    public void SetPetugas()
    {
        Preferences.Default.Set(KeyUserType, UserRoleType.Petugas);
        Preferences.Default.Remove(KeyDosenId);
        Preferences.Default.Remove(KeyMahasiswaId);
        OnChange?.Invoke();
    }

    public void SetDosen(int dosenId)
    {
        Preferences.Default.Set(KeyUserType, UserRoleType.Dosen);
        Preferences.Default.Set(KeyDosenId, dosenId);
        Preferences.Default.Remove(KeyMahasiswaId);
        OnChange?.Invoke();
    }

    public void SetMahasiswa(int mahasiswaId)
    {
        Preferences.Default.Set(KeyUserType, UserRoleType.Mahasiswa);
        Preferences.Default.Set(KeyMahasiswaId, mahasiswaId);
        Preferences.Default.Remove(KeyDosenId);
        OnChange?.Invoke();
    }

    public void Clear()
    {
        Preferences.Default.Remove(KeyUserType);
        Preferences.Default.Remove(KeyDosenId);
        Preferences.Default.Remove(KeyMahasiswaId);
        OnChange?.Invoke();
    }

    // Memastikan ID tersimpan masih valid di server.
    // Jika server mengembalikan 404, identitas dihapus agar diarahkan ke /pilih-pengguna.
    public async Task<bool> EnsureValidDosenAsync(DosenService dosenService)
    {
        if (ActiveUserType != UserRoleType.Dosen || !ActiveDosenId.HasValue)
        {
            return false;
        }

        var result = await dosenService.GetByIdAsync(ActiveDosenId.Value);
        if (result.StatusCode == 404)
        {
            Clear();
            return false;
        }

        return true;
    }

    public async Task<bool> EnsureValidMahasiswaAsync(MahasiswaService mahasiswaService)
    {
        if (ActiveUserType != UserRoleType.Mahasiswa || !ActiveMahasiswaId.HasValue)
        {
            return false;
        }

        var result = await mahasiswaService.GetByIdAsync(ActiveMahasiswaId.Value);
        if (result.StatusCode == 404)
        {
            Clear();
            return false;
        }

        return true;
    }
}
