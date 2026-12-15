namespace AcademicHybridApp.Services;

public enum NotificationKind
{
    Success,
    Error,
    Warning
}

public class NotificationService
{
    private int _version;

    public string? Message { get; private set; }
    public NotificationKind Kind { get; private set; }
    public bool IsSuccess => Kind == NotificationKind.Success;

    public event Action? OnChange;

    public void ShowSuccess(string message) => Show(message, NotificationKind.Success);

    public void ShowError(string message) => Show(message, NotificationKind.Error);

    public void ShowWarning(string message) => Show(message, NotificationKind.Warning);

    public void Clear()
    {
        Message = null;
        OnChange?.Invoke();
    }

    private void Show(string message, NotificationKind kind)
    {
        Message = message;
        Kind = kind;
        OnChange?.Invoke();

        // Pesan hilang setelah 5 detik.
        _ = HideLaterAsync(++_version);
    }

    private async Task HideLaterAsync(int version)
    {
        await Task.Delay(TimeSpan.FromSeconds(5));

        // Hanya hapus jika belum ada pesan terbaru.
        if (version == _version)
        {
            Clear();
        }
    }
}
