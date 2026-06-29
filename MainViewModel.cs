using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using BJlauncherdemo.Models;
using BJlauncherdemo.Commands;
using BJlauncherdemo.Services;

namespace BJlauncherdemo.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly IApiService _apiService;
    private readonly ISystemService _systemService;

    private string _key = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isBusy; 
    private bool _isKeyActivated;

    public string Key
    {
        get => _key;
        set => SetField(ref _key, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetField(ref _isBusy, value);
    }
    
    public bool IsKeyActivated
    {
        get => _isKeyActivated;
        set => SetField(ref _isKeyActivated, value);
    }

    public ObservableCollection<Mod> Mods { get; } = new();
    public ObservableCollection<string> LogMessages { get; } = new();

    public ICommand ActivateKeyCommand { get; }
    public ICommand LaunchGameCommand { get; }

    public MainViewModel()
    {
        // Dependency Injection (DI) olmadan basit başlangıç
        _apiService = new HttpApiService();
        _systemService = new SystemService();

        ActivateKeyCommand = new AsyncRelayCommand(ActivateKey, () => !string.IsNullOrWhiteSpace(Key) && !IsBusy);
        LaunchGameCommand = new RelayCommand(LaunchGame, () => IsKeyActivated);
        
        StatusMessage = "Lütfen bir anahtar girip etkinleştirin.";
        Log("Uygulama başlatıldı.");
    }

    private async Task ActivateKey()
    {
        IsBusy = true;
        Log($"Anahtar etkinleştiriliyor: {Key}");

        var hwid = _systemService.GetHardwareId();
        var response = await _apiService.ActivateKeyAsync(Key, hwid);

        StatusMessage = response.Message;
        Log(response.Message);

        Mods.Clear();
        if (response.Success)
        {
            IsKeyActivated = true;
            foreach (var mod in response.Mods)
            {
                Mods.Add(mod);
            }
            Log($"{response.Mods.Count} mod yüklendi.");
        }
        else
        {
            IsKeyActivated = false;
        }

        IsBusy = false;
    }

    private void LaunchGame()
    {
        Log("Oyun başlatılıyor...");
        StatusMessage = "Oyun başlatılıyor...";
        _systemService.LaunchGame();
    }

    private void Log(string message)
    {
        LogMessages.Add($"[{System.DateTime.Now:HH:mm:ss}] {message}");
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}