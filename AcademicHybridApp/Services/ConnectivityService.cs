namespace AcademicHybridApp.Services;

public class ConnectivityService : IDisposable
{
    public bool HasInternetAccess => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
    public bool IsApiReachable { get; private set; } = true;

    public event Action? OnChange;

    public ConnectivityService()
    {
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    public void ReportApiSuccess()
    {
        if (!IsApiReachable)
        {
            IsApiReachable = true;
            OnChange?.Invoke();
        }
    }

    public void ReportApiNetworkFailure()
    {
        if (IsApiReachable)
        {
            IsApiReachable = false;
            OnChange?.Invoke();
        }
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        OnChange?.Invoke();
    }

    public void Dispose()
    {
        Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
    }
}
