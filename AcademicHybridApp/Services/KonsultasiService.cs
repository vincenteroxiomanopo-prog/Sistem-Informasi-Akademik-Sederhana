using System.Net.Http.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public class KonsultasiService : ApiServiceBase
{
    private const string Endpoint = "api/konsultasi";

    public KonsultasiService(HttpClient http, ConnectivityService connectivity) : base(http, connectivity)
    {
    }

    public Task<ServiceResult<KonsultasiModel>> GetByIdAsync(int id) =>
        GetDataAsync<KonsultasiModel>($"{Endpoint}/{id}");

    public Task<ServiceResult<List<KonsultasiModel>>> GetByMahasiswaAsync(int mahasiswaId) =>
        GetDataAsync<List<KonsultasiModel>>($"api/mahasiswa/{mahasiswaId}/konsultasi");

    public Task<ServiceResult<List<KonsultasiModel>>> GetByDosenAsync(int dosenId) =>
        GetDataAsync<List<KonsultasiModel>>($"api/dosen/{dosenId}/konsultasi");

    public Task<ServiceResult<KonsultasiModel>> CreateAsync(KonsultasiCreateRequestModel request) =>
        ExecuteWithResultAsync<KonsultasiModel>(
            () => Http.PostAsJsonAsync(Endpoint, request),
            "Permohonan konsultasi berhasil diajukan.");

    public Task<ServiceResult> UpdateTopikAsync(int id, KonsultasiUpdateRequestModel request) =>
        ExecuteAsync(
            () => Http.PutAsJsonAsync($"{Endpoint}/{id}", request),
            "Topik konsultasi berhasil diperbarui.");

    public Task<ServiceResult> SetujuiAsync(int id, int dosenId) =>
        ExecuteAsync(
            () => Http.PutAsJsonAsync($"{Endpoint}/{id}/setujui", new SetujuiRequestModel { DosenId = dosenId }),
            "Permohonan konsultasi disetujui.");

    public Task<ServiceResult> TolakAsync(int id, int dosenId, string alasanPenolakan) =>
        ExecuteAsync(
            () => Http.PutAsJsonAsync($"{Endpoint}/{id}/tolak", new TolakRequestModel
            {
                DosenId = dosenId,
                AlasanPenolakan = alasanPenolakan
            }),
            "Permohonan konsultasi ditolak.");

    public Task<ServiceResult> SelesaikanAsync(int id, int dosenId, string catatanDosen) =>
        ExecuteAsync(
            () => Http.PutAsJsonAsync($"{Endpoint}/{id}/selesaikan", new SelesaikanRequestModel
            {
                DosenId = dosenId,
                CatatanDosen = catatanDosen
            }),
            "Konsultasi berhasil diselesaikan.");

    public Task<ServiceResult> BatalkanAsync(int id, int mahasiswaId) =>
        ExecuteAsync(
            () => Http.PutAsJsonAsync($"{Endpoint}/{id}/batalkan", new BatalkanRequestModel { MahasiswaId = mahasiswaId }),
            "Konsultasi berhasil dibatalkan.");

    public Task<ServiceResult<KonsultasiModel>> CheckInAsync(int id, CheckInRequestModel request) =>
        ExecuteWithResultAsync<KonsultasiModel>(
            () => Http.PostAsJsonAsync($"{Endpoint}/{id}/check-in", request),
            "Check-in kehadiran berhasil dicatat.");
}
