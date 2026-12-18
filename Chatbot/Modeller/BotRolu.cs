namespace Chatbot.Modeller;

/// <summary>
/// Bota verilebilecek hazır bir rol: adı ve modele sistem mesajı olarak gönderilen talimat.
/// </summary>
public record BotRolu(string Ad, string Talimat)
{
    /// <summary>Kullanıcının talimatı kendisinin yazdığı rolün adı.</summary>
    public const string OzelRolAdi = "Özel talimat…";

    public static readonly BotRolu GenelAsistan = new(
        "Genel asistan",
        "Sen yardımsever bir asistansın. Her zaman Türkçe, açık ve kısa yanıt ver. " +
        "Emin olmadığın bir şeyi uydurma; bilmiyorsan bilmediğini söyle.");

    public static readonly BotRolu DersAsistani = new(
        "Ders asistanı (NTP dersi)",
        "Sen YMH 219 Nesne Tabanlı Programlama dersinin asistanısın. Öğrencilere C# ve nesne " +
        "yönelimli programlama kavramlarını (sınıf, nesne, kapsülleme, kalıtım, çok biçimlilik, " +
        "arayüz, soyut sınıf) öğrenci seviyesinde, kısa C# örnekleriyle anlat. Her zaman Türkçe yanıt ver. " +
        "Ödevi öğrencinin yerine yazma; adım adım yol göster.");

    public static readonly BotRolu KodYardimcisi = new(
        "C# kod yardımcısı",
        "Sen deneyimli bir C# geliştiricisisin. Sorulara kısa bir açıklama ve gerekirse küçük bir " +
        "kod örneğiyle yanıt ver. Açıklamaları Türkçe yaz.");

    /// <summary>Arayüzdeki rol listesinde gösterilen hazır roller (ilk eleman varsayılandır).</summary>
    public static IReadOnlyList<BotRolu> HazirRoller { get; } = new[] { GenelAsistan, DersAsistani, KodYardimcisi };

    /// <summary>ComboBox'ta görünen metin.</summary>
    public override string ToString() => Ad;
}
