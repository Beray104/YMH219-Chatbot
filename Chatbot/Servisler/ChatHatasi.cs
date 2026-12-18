namespace Chatbot.Servisler;

/// <summary>Sohbet servisinde oluşabilecek hata türleri. Arayüz bunlara göre mesaj gösterir.</summary>
public enum ChatHataTuru
{
    /// <summary>Ollama çalışmıyor veya adrese ulaşılamıyor.</summary>
    BaglantiYok,
    /// <summary>Model belirlenen sürede yanıt vermedi.</summary>
    ZamanAsimi,
    /// <summary>İstenen model bilgisayarda indirilmemiş.</summary>
    ModelBulunamadi,
    /// <summary>Kullanıcı isteği iptal etti.</summary>
    IptalEdildi,
    /// <summary>Gönderilen istek geçersiz (ör. boş mesaj).</summary>
    GecersizIstek,
    /// <summary>Servis hata döndü veya anlaşılamayan bir yanıt verdi.</summary>
    ServisHatasi
}

/// <summary>
/// ChatServisi'nin fırlattığı tek hata sınıfı. Arayüz HttpRequestException, JsonException gibi
/// alt düzey hatalarla uğraşmaz; yalnızca bu sınıfı yakalar ve <see cref="Tur"/>'e bakar.
/// </summary>
public class ChatHatasi : Exception
{
    public ChatHataTuru Tur { get; }

    public ChatHatasi(ChatHataTuru tur, string mesaj, Exception? icHata = null)
        : base(mesaj, icHata)
    {
        Tur = tur;
    }
}
