using System.Net.Http.Json;

namespace AcademicHybridApp.Services;

// Logic semua service: mengirim request, membaca hasil,
// menangani API yang tidak bisa dihubungi.
public abstract class ApiServiceBase
{
    protected readonly HttpClient Http;
    private readonly ConnectivityService _connectivity;

    protected ApiServiceBase(HttpClient http, ConnectivityService connectivity)
    {
        Http = http;
        _connectivity = connectivity;
    }

    // Request GET
    protected async Task<ServiceResult<T>> GetDataAsync<T>(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await Http.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return ServiceResult<T>.Failure(
                    await ApiErrorReader.ReadMessageAsync(response),
                    statusCode: (int)response.StatusCode,
                    isNetworkError: false);
            }

            var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
            _connectivity.ReportApiSuccess();

            return data is null
                ? ServiceResult<T>.Failure("Data dari server kosong atau tidak dapat dibaca.", statusCode: (int)response.StatusCode)
                : ServiceResult<T>.Success(data, statusCode: (int)response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return ServiceResult<T>.Failure("Permintaan dibatalkan oleh pengguna.", isNetworkError: false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _connectivity.ReportApiNetworkFailure();
            return ServiceResult<T>.Failure(ApiErrorReader.ServerUnreachable, isNetworkError: true);
        }
    }

    // Request POST, PUT, DELETE tanpa membaca response body
    protected Task<ServiceResult> ExecuteAsync(
        Func<Task<HttpResponseMessage>> request, string successMessage) =>
        ExecuteAsync(_ => request(), successMessage, CancellationToken.None);

    protected async Task<ServiceResult> ExecuteAsync(
        Func<CancellationToken, Task<HttpResponseMessage>> request,
        string successMessage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await request(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _connectivity.ReportApiSuccess();
                return ServiceResult.Success(successMessage, statusCode: (int)response.StatusCode);
            }

            return ServiceResult.Failure(
                await ApiErrorReader.ReadMessageAsync(response),
                statusCode: (int)response.StatusCode,
                isNetworkError: false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return ServiceResult.Failure("Permintaan dibatalkan oleh pengguna.", isNetworkError: false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _connectivity.ReportApiNetworkFailure();
            return ServiceResult.Failure(ApiErrorReader.ServerUnreachable, isNetworkError: true);
        }
    }

    // Request POST/PUT yang mengembalikan response body (misal 201 Created atau 200 OK)
    protected Task<ServiceResult<T>> ExecuteWithResultAsync<T>(
        Func<Task<HttpResponseMessage>> request, string successMessage = "") =>
        ExecuteWithResultAsync<T>(_ => request(), successMessage, CancellationToken.None);

    protected async Task<ServiceResult<T>> ExecuteWithResultAsync<T>(
        Func<CancellationToken, Task<HttpResponseMessage>> request,
        string successMessage = "",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await request(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return ServiceResult<T>.Failure(
                    await ApiErrorReader.ReadMessageAsync(response),
                    statusCode: (int)response.StatusCode,
                    isNetworkError: false);
            }

            var data = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
            _connectivity.ReportApiSuccess();

            return data is null
                ? ServiceResult<T>.Failure("Data dari server kosong atau tidak dapat dibaca.", statusCode: (int)response.StatusCode)
                : ServiceResult<T>.Success(data, successMessage, statusCode: (int)response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return ServiceResult<T>.Failure("Permintaan dibatalkan oleh pengguna.", isNetworkError: false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _connectivity.ReportApiNetworkFailure();
            return ServiceResult<T>.Failure(ApiErrorReader.ServerUnreachable, isNetworkError: true);
        }
    }
}
