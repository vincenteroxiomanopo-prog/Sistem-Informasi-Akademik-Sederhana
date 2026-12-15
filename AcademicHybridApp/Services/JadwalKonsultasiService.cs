using System.Net.Http.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public class JadwalKonsultasiService : ApiServiceBase
{
    private const string Endpoint = "api/jadwal-konsultasi";

    public JadwalKonsultasiService(HttpClient http, ConnectivityService connectivity) : base(http, connectivity)
    {
    }

    public Task<ServiceResult<List<JadwalKonsultasiModel>>> GetAllAsync() =>
        GetDataAsync<List<JadwalKonsultasiModel>>(Endpoint);

    public Task<ServiceResult<JadwalKonsultasiModel>> GetByIdAsync(int id) =>
        GetDataAsync<JadwalKonsultasiModel>($"{Endpoint}/{id}");

    public Task<ServiceResult<List<JadwalKonsultasiModel>>> GetByDosenAsync(int dosenId) =>
        GetDataAsync<List<JadwalKonsultasiModel>>($"api/dosen/{dosenId}/jadwal-konsultasi");

    public Task<ServiceResult<List<JadwalKonsultasiModel>>> GetTersediaByDosenAsync(int dosenId) =>
        GetDataAsync<List<JadwalKonsultasiModel>>($"api/dosen/{dosenId}/jadwal-konsultasi/tersedia");

    public Task<ServiceResult<JadwalKonsultasiModel>> CreateAsync(JadwalKonsultasiRequestModel request) =>
        ExecuteWithResultAsync<JadwalKonsultasiModel>(
            () => Http.PostAsJsonAsync(Endpoint, request),
            "Jadwal konsultasi berhasil ditambahkan.");

    public Task<ServiceResult> UpdateAsync(int id, JadwalKonsultasiRequestModel request) =>
        ExecuteAsync(
            () => Http.PutAsJsonAsync($"{Endpoint}/{id}", request),
            "Jadwal konsultasi berhasil diperbarui.");

    public Task<ServiceResult> DeleteAsync(int id) =>
        ExecuteAsync(
            () => Http.DeleteAsync($"{Endpoint}/{id}"),
            "Jadwal konsultasi berhasil dihapus.");
}
