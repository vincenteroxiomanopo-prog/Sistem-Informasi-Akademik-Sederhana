using System.Net;
using System.Text.Json;

namespace AcademicHybridApp.Services;

public static class ApiErrorReader
{
    // Pesan jika API tidak aktif/terakses
    public const string ServerUnreachable =
        "Tidak dapat menghubungi server. Pastikan API sudah berjalan, lalu coba lagi.";

    // Respons pesan error dari API
    public static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var json = await response.Content.ReadAsStringAsync();

            if (!string.IsNullOrWhiteSpace(json))
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    // Bentuk 1: { "message": "..." }
                    if (root.TryGetProperty("message", out var message)
                        && message.ValueKind == JsonValueKind.String)
                    {
                        var text = message.GetString();
                        if (!string.IsNullOrWhiteSpace(text)) return text;
                    }

                    // Bentuk 2: validasi otomatis ASP.NET: { "errors": { "Email": ["..."] } }
                    if (root.TryGetProperty("errors", out var errors)
                        && errors.ValueKind == JsonValueKind.Object)
                    {
                        var messages = new List<string>();
                        foreach (var field in errors.EnumerateObject())
                        {
                            if (field.Value.ValueKind != JsonValueKind.Array) continue;
                            foreach (var item in field.Value.EnumerateArray())
                            {
                                if (item.GetString() is { } text && !string.IsNullOrWhiteSpace(text))
                                {
                                    messages.Add(text);
                                }
                            }
                        }

                        if (messages.Count > 0) return string.Join(" ", messages);
                    }

                    // Bentuk 3: ProblemDetails (detail / title)
                    if (root.TryGetProperty("detail", out var detail)
                        && detail.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(detail.GetString()))
                    {
                        return detail.GetString()!;
                    }

                    if (root.TryGetProperty("title", out var title)
                        && title.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(title.GetString()))
                    {
                        return title.GetString()!;
                    }
                }
            }
        }
        catch (JsonException)
        {
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Forbidden => "Anda tidak memiliki izin untuk melakukan tindakan ini.",
            HttpStatusCode.NotFound => "Data tidak ditemukan.",
            HttpStatusCode.Conflict => "Data bentrok dengan data yang sudah ada.",
            HttpStatusCode.BadRequest => "Data yang dikirim tidak valid.",
            _ => $"Terjadi kesalahan pada server (kode {(int)response.StatusCode})."
        };
    }
}
