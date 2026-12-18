using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chatbot.Modeller;

namespace Chatbot.Servisler;

/// <summary>
/// Sohbet mantığının tamamı bu sınıftadır: kullanıcının mesajını geçmişe ekler,
/// bütün bağlamı JSON olarak Ollama'ya POST eder, yanıtı çözümleyip geçmişe ekler.
/// Form yalnızca <see cref="GonderAsync"/>'i çağırır; HTTP ve JSON ayrıntılarını bilmez.
/// </summary>
public class ChatServisi
{
    public const string VarsayilanAdres = "http://localhost:11434";
    public const string VarsayilanModel = "qwen2.5:3b";

    /// <summary>
    /// Model ilk istekte belleğe yüklendiği için ilk yanıt uzun sürebilir;
    /// bu yüzden süre çeviri ödevindekinden (15 sn) daha uzun tutuldu.
    /// </summary>
    public static readonly TimeSpan VarsayilanZamanAsimi = TimeSpan.FromSeconds(120);

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly Uri _adres;

    /// <summary>Konuşmanın bağlamı. Arayüz mesajları buradan okur.</summary>
    public KonusmaGecmisi Gecmis { get; } = new();

    /// <summary>Kullanılacak model adı (ör. "qwen2.5:3b").</summary>
    public string Model { get; set; }

    public TimeSpan ZamanAsimi { get; set; } = VarsayilanZamanAsimi;

    /// <summary>Son yanıtın üretilme süresi (Ollama'nın bildirdiği). Durum çubuğunda gösterilir.</summary>
    public TimeSpan? SonYanitSuresi { get; private set; }

    public ChatServisi(HttpClient? http = null, string? adres = null, string? model = null)
    {
        // Zaman aşımını kendimiz (CancellationToken ile) yönetiyoruz; HttpClient'ınki kapalı.
        _http = http ?? new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        _adres = new Uri(string.IsNullOrWhiteSpace(adres) ? VarsayilanAdres : adres.TrimEnd('/') + "/");
        Model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model;
    }

    public string Adres => _adres.ToString().TrimEnd('/');

    /// <summary>
    /// Kullanıcının mesajını gönderir ve botun yanıtını döndürür.
    /// Hata olursa yanıtsız kalan mesaj geçmişten geri alınır ve <see cref="ChatHatasi"/> fırlatılır.
    /// </summary>
    public async Task<Mesaj> GonderAsync(string kullaniciMesaji, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciMesaji))
            throw new ChatHatasi(ChatHataTuru.GecersizIstek, "Boş mesaj gönderilemez.");

        Gecmis.KullaniciMesajiEkle(kullaniciMesaji);
        try
        {
            string yanit = await IstekGonderAsync(Gecmis.BaglamiOlustur(), iptal);
            return Gecmis.AsistanMesajiEkle(yanit);
        }
        catch
        {
            Gecmis.SonKullaniciMesajiniGeriAl();
            throw;
        }
    }

    /// <summary>
    /// Bilgisayarda indirilmiş modellerin adlarını getirir (GET /api/tags).
    /// Arayüzdeki model seçimi bu listeyle doldurulur.
    /// </summary>
    public async Task<List<string>> ModelleriGetirAsync(CancellationToken iptal = default)
    {
        using var zamanAsimi = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var birlesik = CancellationTokenSource.CreateLinkedTokenSource(iptal, zamanAsimi.Token);
        try
        {
            var cevap = await _http.GetFromJsonAsync<OllamaModelListesi>(
                new Uri(_adres, "api/tags"), JsonAyarlari, birlesik.Token);

            return cevap?.Models?
                .Select(m => m.Name)
                .Where(ad => !string.IsNullOrWhiteSpace(ad))
                .OrderBy(ad => ad, StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<string>();
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            throw new ChatHatasi(ChatHataTuru.IptalEdildi, "İstek iptal edildi.");
        }
        catch (OperationCanceledException ex)
        {
            throw new ChatHatasi(ChatHataTuru.ZamanAsimi, "Model listesi alınırken zaman aşımı oluştu.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ChatHatasi(ChatHataTuru.BaglantiYok, $"Ollama'ya ulaşılamadı ({Adres}).", ex);
        }
        catch (JsonException ex)
        {
            throw new ChatHatasi(ChatHataTuru.ServisHatasi, "Model listesi anlaşılamadı.", ex);
        }
    }

    /// <summary>Bağlamı Ollama'nın /api/chat uç noktasına POST eder.</summary>
    private async Task<string> IstekGonderAsync(List<Mesaj> baglam, CancellationToken iptal)
    {
        var govde = new OllamaIstegi(
            Model,
            baglam.Select(m => new OllamaMesaji(m.ApiRolu, m.Icerik)).ToList(),
            Stream: false);

        using var zamanAsimi = new CancellationTokenSource(ZamanAsimi);
        using var birlesik = CancellationTokenSource.CreateLinkedTokenSource(iptal, zamanAsimi.Token);

        HttpResponseMessage cevap;
        try
        {
            cevap = await _http.PostAsJsonAsync(new Uri(_adres, "api/chat"), govde, JsonAyarlari, birlesik.Token);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            throw new ChatHatasi(ChatHataTuru.IptalEdildi, "İstek iptal edildi.");
        }
        catch (OperationCanceledException ex)
        {
            throw new ChatHatasi(ChatHataTuru.ZamanAsimi,
                $"Model {ZamanAsimi.TotalSeconds:0.#} saniye içinde yanıt vermedi.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ChatHatasi(ChatHataTuru.BaglantiYok,
                $"Ollama'ya ulaşılamadı ({Adres}). Ollama'nın açık olduğundan emin olun.", ex);
        }

        using (cevap)
        {
            string icerik;
            try
            {
                icerik = await cevap.Content.ReadAsStringAsync(birlesik.Token);
            }
            catch (OperationCanceledException) when (iptal.IsCancellationRequested)
            {
                throw new ChatHatasi(ChatHataTuru.IptalEdildi, "İstek iptal edildi.");
            }
            catch (OperationCanceledException ex)
            {
                throw new ChatHatasi(ChatHataTuru.ZamanAsimi, "Yanıt okunurken zaman aşımı oluştu.", ex);
            }

            if (!cevap.IsSuccessStatusCode)
                throw HataCevabiniCoz(cevap.StatusCode, icerik);

            return YanitiCoz(icerik);
        }
    }

    /// <summary>Başarılı yanıttaki "message.content" alanını çıkarır.</summary>
    private string YanitiCoz(string json)
    {
        OllamaCevabi? cevap;
        try
        {
            cevap = JsonSerializer.Deserialize<OllamaCevabi>(json, JsonAyarlari);
        }
        catch (JsonException ex)
        {
            throw new ChatHatasi(ChatHataTuru.ServisHatasi, "Servisten anlaşılamayan bir yanıt geldi.", ex);
        }

        if (!string.IsNullOrEmpty(cevap?.Error))
            throw new ChatHatasi(ChatHataTuru.ServisHatasi, $"Servis hatası: {cevap.Error}");

        string? metin = cevap?.Message?.Content?.Trim();
        if (string.IsNullOrEmpty(metin))
            throw new ChatHatasi(ChatHataTuru.ServisHatasi, "Model boş bir yanıt döndürdü.");

        SonYanitSuresi = cevap!.TotalDuration is long ns ? TimeSpan.FromTicks(ns / 100) : null;
        return metin;
    }

    /// <summary>Hata durum kodunu ve gövdedeki "error" alanını anlaşılır bir mesaja çevirir.</summary>
    private ChatHatasi HataCevabiniCoz(HttpStatusCode kod, string govde)
    {
        string? servisMesaji = null;
        try
        {
            servisMesaji = JsonSerializer.Deserialize<OllamaCevabi>(govde, JsonAyarlari)?.Error;
        }
        catch (JsonException) { /* gövde JSON değilse durum koduna göre karar verilir */ }

        if (kod == HttpStatusCode.NotFound &&
            (servisMesaji?.Contains("not found", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return new ChatHatasi(ChatHataTuru.ModelBulunamadi,
                $"'{Model}' modeli bulunamadı. İndirmek için: ollama pull {Model}");
        }

        string ayrinti = string.IsNullOrWhiteSpace(servisMesaji) ? "" : $": {servisMesaji}";
        return (int)kod >= 500
            ? new ChatHatasi(ChatHataTuru.ServisHatasi, $"Ollama bir hata döndürdü ({(int)kod}){ayrinti}")
            : new ChatHatasi(ChatHataTuru.GecersizIstek, $"İstek reddedildi ({(int)kod}){ayrinti}");
    }

    // --- Ollama /api/chat JSON gövdeleri (yalnızca bu sınıf kullanır) ---

    private record OllamaMesaji(string Role, string Content);

    private record OllamaIstegi(string Model, List<OllamaMesaji> Messages, bool Stream);

    private class OllamaCevabi
    {
        public OllamaMesaji? Message { get; set; }
        public bool Done { get; set; }
        public long? TotalDuration { get; set; }
        public string? Error { get; set; }
    }

    private class OllamaModelListesi
    {
        public List<OllamaModelBilgisi>? Models { get; set; }
    }

    private class OllamaModelBilgisi
    {
        public string Name { get; set; } = "";
    }
}
