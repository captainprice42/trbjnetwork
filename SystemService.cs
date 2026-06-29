using System;
using System.Diagnostics;
using System.Linq;
using System.Management;

namespace BJlauncherdemo.Services;

public interface ISystemService
{
    string GetHardwareId();
    void LaunchGame();
}

public class SystemService : ISystemService
{
    public string GetHardwareId()
    {
        // Anakart seri numarasını alarak daha güvenilir bir HWID oluşturuyoruz.
        // Bu kod sadece Windows üzerinde çalışır.
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard");
            using var collection = searcher.Get();
            var serialNumber = collection.OfType<ManagementObject>().Select(mo => mo["SerialNumber"]?.ToString() ?? "").FirstOrDefault();
            
            return string.IsNullOrEmpty(serialNumber) ? GetFallbackHardwareId() : serialNumber;
        }
        catch
        {
            // WMI sorgusu başarısız olursa veya yetki yoksa fallback bir ID döndür.
            return GetFallbackHardwareId();
        }
    }

    public void LaunchGame()
    {
        Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true });
    }
    
    private string GetFallbackHardwareId()
    {
        // En kötü senaryo için makine adını ve işlemci sayısını birleştir.
        return $"{Environment.MachineName}-{Environment.ProcessorCount}";
    }
}