using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chatbot.Modeller;

namespace Chatbot.Servisler;

/// <summary>Dosyadan okunan bir sohbetin içeriği.</summary>
public record SohbetKaydi(string? Model, string? SistemTalimati, DateTime KayitZamani, List<Mesaj> Mesajlar);

/// <summary>
/// Sohbet geçmişini dosyaya kaydeder ve dosyadan okur.
/// .json dosyası tekrar açılabilir (model, rol ve bütün mesajlar geri gelir);
/// .txt yalnızca okumak/paylaşmak için düz metin çıktısıdır.
/// </summary>
public static class SohbetDosyasi
{
    public const int DosyaSurumu = 1;
    public const string DosyaFiltresi = "Sohbet dosyası (*.json)|*.json";
    public const string KaydetFiltresi = "Sohbet dosyası (*.json)|*.json|Düz metin (*.txt)|*.txt";

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        // Türkçe karakterler dosyada ç gibi kaçışlarla değil, okunabilir şekilde yazılsın.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Geçmişi verilen yola kaydeder. Uzantı .txt ise düz metin, değilse JSON yazar.</summary>
    public static void Kaydet(string yol, KonusmaGecmisi gecmis, string model)
    {
        ArgumentNullException.ThrowIfNull(gecmis);
        if (string.IsNullOrWhiteSpace(yol))
            throw new ArgumentException("Dosya yolu boş olamaz.", nameof(yol));

        string icerik = Path.GetExtension(yol).Equals(".txt", StringComparison.OrdinalIgnoreCase)
            ? MetinOlustur(gecmis, model)
            : JsonSerializer.Serialize(new DosyaIcerigi
            {
                Surum = DosyaSurumu,
                Model = model,
                SistemTalimati = gecmis.SistemTalimati,
                KayitZamani = DateTime.Now,
                Mesajlar = gecmis.Mesajlar
                    .Select(m => new DosyaMesaji { Rol = m.Rol, Icerik = m.Icerik, Zaman = m.Zaman })
                    .ToList()
            }, JsonAyarlari);

        // Önce geçici dosyaya yazılır; yazma yarıda kesilirse eski dosya bozulmaz.
        string gecici = yol + ".tmp";
        File.WriteAllText(gecici, icerik, new UTF8Encoding(true));
        File.Move(gecici, yol, overwrite: true);
    }

    /// <summary>
    /// JSON sohbet dosyasını okur. Dosya bozuksa veya bu uygulamaya ait değilse
    /// <see cref="InvalidDataException"/> fırlatır.
    /// </summary>
    public static SohbetKaydi Yukle(string yol)
    {
        if (!File.Exists(yol))
            throw new FileNotFoundException($"Dosya bulunamadı: {Path.GetFileName(yol)}", yol);

        string json = File.ReadAllText(yol);

        DosyaIcerigi? dosya;
        try
        {
            dosya = JsonSerializer.Deserialize<DosyaIcerigi>(json, JsonAyarlari);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Dosya geçerli bir sohbet dosyası değil (JSON okunamadı).", ex);
        }

        if (dosya?.Mesajlar is null || dosya.Surum < 1)
            throw new InvalidDataException("Dosya bu uygulamaya ait bir sohbet dosyası değil.");
        if (dosya.Surum > DosyaSurumu)
            throw new InvalidDataException("Dosya uygulamanın daha yeni bir sürümüyle kaydedilmiş.");

        var mesajlar = new List<Mesaj>();
        foreach (var m in dosya.Mesajlar)
        {
            // Sistem mesajları listeye ait değildir; boş mesajlar atlanır.
            if (m.Rol == MesajRolu.Sistem || string.IsNullOrWhiteSpace(m.Icerik)) continue;
            mesajlar.Add(new Mesaj(m.Rol, m.Icerik, m.Zaman));
        }

        return new SohbetKaydi(dosya.Model, dosya.SistemTalimati, dosya.KayitZamani, mesajlar);
    }

    private static string MetinOlustur(KonusmaGecmisi gecmis, string model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("YMH219 Chatbot - Sohbet Kaydı");
        sb.AppendLine($"Tarih : {DateTime.Now:dd.MM.yyyy HH:mm}");
        sb.AppendLine($"Model : {model}");
        if (!string.IsNullOrWhiteSpace(gecmis.SistemTalimati))
            sb.AppendLine($"Rol   : {gecmis.SistemTalimati}");
        sb.AppendLine(new string('-', 60));

        foreach (var m in gecmis.Mesajlar)
        {
            sb.AppendLine();
            sb.AppendLine($"[{m.Zaman:HH:mm}] {(m.Rol == MesajRolu.Kullanici ? "Sen" : "Bot")}:");
            sb.AppendLine(m.Icerik);
        }
        return sb.ToString();
    }

    // --- Dosyadaki JSON yapısı ---

    private class DosyaIcerigi
    {
        public int Surum { get; set; }
        public string? Model { get; set; }
        public string? SistemTalimati { get; set; }
        public DateTime KayitZamani { get; set; }
        public List<DosyaMesaji>? Mesajlar { get; set; }
    }

    private class DosyaMesaji
    {
        public MesajRolu Rol { get; set; }
        public string Icerik { get; set; } = "";
        public DateTime Zaman { get; set; }
    }
}
