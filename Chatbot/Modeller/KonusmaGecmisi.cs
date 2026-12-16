namespace Chatbot.Modeller;

/// <summary>
/// Sohbetin bağlamını tutar. Model her istekte önceki mesajları da görmezse
/// "az önce ne demiştim?" gibi sorulara cevap veremez; bu yüzden bütün mesajlar
/// bir listede saklanır ve her istekte modele birlikte gönderilir.
/// </summary>
public class KonusmaGecmisi
{
    /// <summary>
    /// Modele gönderilecek en fazla mesaj sayısı (sistem talimatı hariç).
    /// Küçük modellerin bağlam penceresi sınırlı olduğu için en eski mesajlar dışarıda bırakılır;
    /// arayüzdeki geçmiş ise silinmez.
    /// </summary>
    public const int VarsayilanBaglamSiniri = 20;

    private readonly List<Mesaj> _mesajlar = new();

    /// <summary>Geçmiş her değiştiğinde (ekleme, silme, temizleme) tetiklenir.</summary>
    public event EventHandler? Degisti;

    /// <summary>Kullanıcı ve bot mesajları, eskiden yeniye. Dışarıdan değiştirilemez.</summary>
    public IReadOnlyList<Mesaj> Mesajlar => _mesajlar;

    /// <summary>Bota verilen rol/talimat. Boşsa modele sistem mesajı gönderilmez.</summary>
    public string? SistemTalimati { get; set; }

    public int MesajSayisi => _mesajlar.Count;
    public bool BosMu => _mesajlar.Count == 0;

    public Mesaj KullaniciMesajiEkle(string icerik) => Ekle(new Mesaj(MesajRolu.Kullanici, icerik));

    public Mesaj AsistanMesajiEkle(string icerik) => Ekle(new Mesaj(MesajRolu.Asistan, icerik));

    /// <summary>Hazır bir mesajı ekler (ör. dosyadan yüklerken). Sistem mesajları listeye girmez.</summary>
    public Mesaj Ekle(Mesaj mesaj)
    {
        ArgumentNullException.ThrowIfNull(mesaj);
        if (mesaj.Rol == MesajRolu.Sistem)
            throw new ArgumentException("Sistem talimatı SistemTalimati özelliğiyle ayarlanır.", nameof(mesaj));

        _mesajlar.Add(mesaj);
        Degisti?.Invoke(this, EventArgs.Empty);
        return mesaj;
    }

    /// <summary>
    /// Son kullanıcı mesajını geri alır. Servise ulaşılamadığında kullanılır:
    /// yanıtı gelmeyen soru geçmişte kalırsa bir sonraki istekte model iki soruyu art arda görür.
    /// </summary>
    public Mesaj? SonKullaniciMesajiniGeriAl()
    {
        if (_mesajlar.Count == 0 || _mesajlar[^1].Rol != MesajRolu.Kullanici)
            return null;

        var son = _mesajlar[^1];
        _mesajlar.RemoveAt(_mesajlar.Count - 1);
        Degisti?.Invoke(this, EventArgs.Empty);
        return son;
    }

    /// <summary>Bütün mesajları siler. Sistem talimatı korunur.</summary>
    public void Temizle()
    {
        if (_mesajlar.Count == 0) return;
        _mesajlar.Clear();
        Degisti?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Modele gönderilecek mesajları hazırlar: (varsa) sistem talimatı en başta,
    /// ardından en son <paramref name="enFazla"/> mesaj.
    /// </summary>
    public List<Mesaj> BaglamiOlustur(int enFazla = VarsayilanBaglamSiniri)
    {
        if (enFazla < 1)
            throw new ArgumentOutOfRangeException(nameof(enFazla), "En az 1 mesaj gönderilmelidir.");

        var baglam = new List<Mesaj>();
        if (!string.IsNullOrWhiteSpace(SistemTalimati))
            baglam.Add(new Mesaj(MesajRolu.Sistem, SistemTalimati));

        int baslangic = Math.Max(0, _mesajlar.Count - enFazla);
        baglam.AddRange(_mesajlar.Skip(baslangic));
        return baglam;
    }
}
