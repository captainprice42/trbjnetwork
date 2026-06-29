using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BJlauncherdemo.Models;

namespace BJlauncherdemo.Services;

public class HttpApiService : IApiService
{
    private readonly HttpClient _httpClient;
    // ÖNEMLİ: Bu URL'yi kendi Firebase projenizin URL'si ile değiştirin!
    // Firebase Console'dan kopyaladığınız URL'yi buraya yapıştırın.
    // VERCEL'den aldığınız URL'yi buraya yapıştırın. Örnek: "https://proje-adi.vercel.app/api/activateKey"
    private const string CloudFunctionUrl = "https://trbjnetwork.vercel.app/api/activateKey"; // Örnek olarak dolduruldu, kendi URL'nizle değiştirin!

    public HttpApiService()
    {
        _httpClient = new HttpClient();
    }

    public async Task<ActivationResponse> ActivateKeyAsync(string key, string hwid)
    {
        // Cloud Function'a gönderilecek veri yapısı
        var requestData = new { key, hwid };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(CloudFunctionUrl, requestData);

            if (response.IsSuccessStatusCode)
            {
                // Vercel doğrudan nesneyi döndürür.
                var activationResponse = await response.Content.ReadFromJsonAsync<ActivationResponse>(new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                return activationResponse ?? new ActivationResponse { Success = false, Message = "Sunucudan geçersiz yanıt alındı." };
            }
            else
            {
                // Hata durumunda Firebase'den gelen hata mesajını yakala
                try
                {
                    var errorResponse = await response.Content.ReadFromJsonAsync<ActivationResponse>(new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    return errorResponse ?? new ActivationResponse { Success = false, Message = "Bilinmeyen bir sunucu hatası oluştu." };
                }
                catch (JsonException) // Yanıt JSON değilse (örn: HTML 404 sayfası)
                {
                    var errorText = await response.Content.ReadAsStringAsync();
                    var safeErrorText = errorText.Length > 150 ? errorText.Substring(0, 150) : errorText;
                    return new ActivationResponse { Success = false, Message = $"Sunucudan geçersiz yanıt alındı (HTTP {(int)response.StatusCode}). Yanıt: {safeErrorText}" };
                }
            }
        }
        catch (Exception ex)
        {
            // Ağ hatası veya JSON parse hatası gibi durumlar için
            return new ActivationResponse { Success = false, Message = $"İstemci hatası: {ex.Message}" };
        }
    }
}