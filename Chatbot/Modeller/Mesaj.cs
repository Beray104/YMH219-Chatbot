namespace Chatbot.Modeller;

/// <summary>Bir mesajı kimin yazdığını belirtir.</summary>
public enum MesajRolu
{
    /// <summary>Bota verilen talimat (ör. "Sen bir ders asistanısın"). Arayüzde gösterilmez.</summary>
    Sistem,
    /// <summary>Kullanıcının yazdığı mesaj.</summary>
    Kullanici,
    /// <summary>Botun (modelin) verdiği yanıt.</summary>
    Asistan
}

/// <summary>
/// Sohbetteki tek bir mesaj: kim yazdı, ne yazdı, ne zaman yazdı.
/// </summary>
public class Mesaj
{
    public MesajRolu Rol { get; }
    public string Icerik { get; }
    public DateTime Zaman { get; }

    public Mesaj(MesajRolu rol, string icerik, DateTime? zaman = null)
    {
        if (string.IsNullOrWhiteSpace(icerik))
            throw new ArgumentException("Mesaj içeriği boş olamaz.", nameof(icerik));

        Rol = rol;
        Icerik = icerik.Trim();
        Zaman = zaman ?? DateTime.Now;
    }

    /// <summary>
    /// Ollama (ve OpenAI uyumlu API'ler) rolleri İngilizce bekler:
    /// "system", "user", "assistant".
    /// </summary>
    public string ApiRolu => Rol switch
    {
        MesajRolu.Sistem => "system",
        MesajRolu.Kullanici => "user",
        MesajRolu.Asistan => "assistant",
        _ => throw new InvalidOperationException($"Bilinmeyen rol: {Rol}")
    };

    /// <summary>API'den gelen rol metnini enum değerine çevirir.</summary>
    public static MesajRolu RolCoz(string apiRolu) => apiRolu?.ToLowerInvariant() switch
    {
        "system" => MesajRolu.Sistem,
        "user" => MesajRolu.Kullanici,
        "assistant" => MesajRolu.Asistan,
        _ => throw new ArgumentException($"Bilinmeyen rol: {apiRolu}", nameof(apiRolu))
    };

    public override string ToString() => $"[{Zaman:HH:mm}] {Rol}: {Icerik}";
}
