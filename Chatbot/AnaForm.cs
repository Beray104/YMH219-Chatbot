using System.Diagnostics;
using Chatbot.Arayuz;
using Chatbot.Modeller;
using Chatbot.Servisler;

namespace Chatbot;

/// <summary>
/// Sohbet penceresi. Yalnızca kullanıcıyla ilgilenir: mesajı alır, ChatServisi'ne verir,
/// sonucu balon olarak gösterir. HTTP/JSON ayrıntıları ChatServisi'ndedir.
/// </summary>
public partial class AnaForm : Form
{
    private readonly ChatServisi _servis;
    private CancellationTokenSource? _iptal;
    private readonly Stopwatch _beklemeSuresi = new();

    // Rol listesinde son seçili gerçek eleman (Özel talimat penceresinde Vazgeç'e basılırsa geri dönülür).
    private int _oncekiRolIndeksi;
    private string _ozelTalimat = "";
    // Kod içinden ComboBox doldurulurken SelectedIndexChanged olaylarını yok saymak için.
    private bool _kodlaDegisiyor;
    // Komut satırında --ac ile verilen sohbet dosyası (açılışta yüklenir).
    private readonly string? _acilacakDosya;

    public AnaForm(string[] argumanlar)
    {
        InitializeComponent();

        // Komut satırı: --api <adres> --model <ad> --ac <sohbet.json>
        _acilacakDosya = ArgumanDegeri(argumanlar, "--ac");
        _servis = new ChatServisi(
            adres: ArgumanDegeri(argumanlar, "--api"),
            model: ArgumanDegeri(argumanlar, "--model"));

        modelLabel.Text = $"Ollama: {_servis.Adres}";
        sohbetPaneli.ClientSizeChanged += (_, _) => BalonlariYerlestir();

        // Rol listesi: hazır roller + "Özel talimat…". Varsayılan: Genel asistan.
        _kodlaDegisiyor = true;
        foreach (var rol in BotRolu.HazirRoller) rolComboBox.Items.Add(rol);
        rolComboBox.Items.Add(BotRolu.OzelRolAdi);
        rolComboBox.SelectedIndex = 0;
        _kodlaDegisiyor = false;
        _servis.Gecmis.SistemTalimati = BotRolu.GenelAsistan.Talimat;

        modelComboBox.Items.Add(_servis.Model);
        modelComboBox.SelectedIndex = 0;
    }

    private static string? ArgumanDegeri(string[] argumanlar, string ad)
    {
        int i = Array.IndexOf(argumanlar, ad);
        return i >= 0 && i + 1 < argumanlar.Length ? argumanlar[i + 1] : null;
    }

    private async void AnaForm_Shown(object? sender, EventArgs e)
    {
        KarsilamaBalonuEkle();
        mesajTextBox.Focus();
        await ModelleriYukleAsync();

        if (_acilacakDosya is not null)
        {
            try
            {
                SohbetiYukle(SohbetDosyasi.Yukle(_acilacakDosya), Path.GetFileName(_acilacakDosya));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                MessageBox.Show(this, "Sohbet açılamadı:\n" + ex.Message, "Sohbet Aç",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    /// <summary>Karşılama balonu yalnızca ekranda görünür; geçmişe eklenmez, modele gönderilmez.</summary>
    private void KarsilamaBalonuEkle() =>
        BalonEkle(new MesajBalonu(MesajRolu.Asistan,
            "Merhaba! Ben bilgisayarınızda çalışan yerel bir dil modeliyim. Bana bir şey sorabilirsiniz. " +
            "Üstteki menüden modeli ve rolümü değiştirebilir, /temizle yazarak sohbeti sıfırlayabilirsiniz.",
            DateTime.Now));

    // ---------------- Model seçimi ----------------

    /// <summary>Ollama'daki indirilmiş modelleri listeye doldurur.</summary>
    private async Task ModelleriYukleAsync()
    {
        yenileButton.Enabled = false;
        durumLabel.Text = "Model listesi alınıyor…";
        try
        {
            List<string> modeller = await _servis.ModelleriGetirAsync();
            if (modeller.Count == 0)
            {
                durumLabel.Text = $"Ollama'da indirilmiş model yok. İndirmek için: ollama pull {ChatServisi.VarsayilanModel}";
                return;
            }

            // Seçili model listede yoksa ilk modele geç.
            if (!modeller.Contains(_servis.Model)) _servis.Model = modeller[0];

            _kodlaDegisiyor = true;
            modelComboBox.Items.Clear();
            foreach (var ad in modeller) modelComboBox.Items.Add(ad);
            modelComboBox.SelectedItem = _servis.Model;
            _kodlaDegisiyor = false;

            durumLabel.Text = $"Hazır  ·  {modeller.Count} model bulundu";
        }
        catch (ChatHatasi h)
        {
            // Başlangıçta mesaj kutusu göstermiyoruz; ilk mesajda zaten ayrıntılı uyarı çıkar.
            durumLabel.Text = "Model listesi alınamadı: " + h.Message;
        }
        finally
        {
            _kodlaDegisiyor = false;
            yenileButton.Enabled = _iptal is null;
        }
    }

    private async void yenileButton_Click(object? sender, EventArgs e) => await ModelleriYukleAsync();

    private void modelComboBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_kodlaDegisiyor || modelComboBox.SelectedItem is not string ad || ad == _servis.Model) return;
        _servis.Model = ad;
        durumLabel.Text = $"Model değiştirildi: {ad} (sonraki mesajdan itibaren kullanılacak)";
    }

    // ---------------- Rol / sistem talimatı ----------------

    private void rolComboBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_kodlaDegisiyor) return;

        if (rolComboBox.SelectedItem is BotRolu rol)
        {
            TalimatiUygula(rol.Talimat, rol.Ad);
            _oncekiRolIndeksi = rolComboBox.SelectedIndex;
            return;
        }

        // "Özel talimat…" seçildi: talimatı kullanıcıya yazdır.
        string baslangic = _ozelTalimat.Length > 0 ? _ozelTalimat : _servis.Gecmis.SistemTalimati ?? "";
        if (OzelTalimatSor(baslangic) is string yeni)
        {
            _ozelTalimat = yeni;
            TalimatiUygula(yeni, "Özel");
            _oncekiRolIndeksi = rolComboBox.SelectedIndex;
        }
        else
        {
            _kodlaDegisiyor = true;
            rolComboBox.SelectedIndex = _oncekiRolIndeksi;
            _kodlaDegisiyor = false;
        }
    }

    private void talimatButton_Click(object? sender, EventArgs e)
    {
        string mevcut = _servis.Gecmis.SistemTalimati ?? "";
        if (OzelTalimatSor(mevcut) is not string yeni || yeni == mevcut) return;

        // Hazır bir rolün talimatı değiştirildiyse artık "Özel" sayılır.
        _ozelTalimat = yeni;
        _kodlaDegisiyor = true;
        rolComboBox.SelectedItem = BotRolu.OzelRolAdi;
        _kodlaDegisiyor = false;
        _oncekiRolIndeksi = rolComboBox.SelectedIndex;
        TalimatiUygula(yeni, "Özel");
    }

    /// <summary>Talimat penceresini açar; Tamam'a basılırsa yeni talimatı, Vazgeç'te null döndürür.</summary>
    private string? OzelTalimatSor(string mevcut)
    {
        using var pencere = new TalimatForm(mevcut);
        return pencere.ShowDialog(this) == DialogResult.OK ? pencere.Talimat : null;
    }

    private void TalimatiUygula(string talimat, string rolAdi)
    {
        _servis.Gecmis.SistemTalimati = talimat;
        durumLabel.Text = $"Rol: {rolAdi} (sonraki mesajdan itibaren geçerli)";
    }

    // ---------------- Geçmişi temizleme ----------------

    private void temizleButton_Click(object? sender, EventArgs e) => GecmisiTemizle(onaySor: true);

    /// <summary>
    /// Konuşma geçmişini siler: bot önceki mesajları artık hatırlamaz.
    /// Sistem talimatı (rol) ve seçili model korunur.
    /// </summary>
    private void GecmisiTemizle(bool onaySor)
    {
        if (_iptal != null) return;
        if (_servis.Gecmis.BosMu)
        {
            durumLabel.Text = "Geçmiş zaten boş.";
            return;
        }

        if (onaySor && MessageBox.Show(this,
                $"{_servis.Gecmis.MesajSayisi} mesajlık sohbet geçmişi silinsin mi?\n\nBot önceki mesajları artık hatırlamayacak.",
                "Geçmişi Temizle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _servis.Gecmis.Temizle();
        EkraniGecmistenCiz();
        durumLabel.Text = "Sohbet geçmişi temizlendi.";
        mesajTextBox.Focus();
    }

    /// <summary>Bütün balonları siler ve geçmişteki mesajlardan yeniden oluşturur.</summary>
    private void EkraniGecmistenCiz()
    {
        sohbetPaneli.SuspendLayout();
        foreach (var balon in sohbetPaneli.Controls.OfType<MesajBalonu>().ToList())
            BalonKaldir(balon);
        KarsilamaBalonuEkle();
        foreach (var mesaj in _servis.Gecmis.Mesajlar)
            BalonEkle(MesajBalonu.Olustur(mesaj));
        sohbetPaneli.ResumeLayout();
        EnAltaKaydir();
    }

    // ---------------- Dosyaya kaydetme / dosyadan okuma ----------------

    private void kaydetButton_Click(object? sender, EventArgs e)
    {
        if (_servis.Gecmis.BosMu)
        {
            MessageBox.Show(this, "Kaydedilecek mesaj yok. Önce bot ile sohbet edin.", "Sohbeti Kaydet",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var pencere = new SaveFileDialog
        {
            Title = "Sohbeti Kaydet",
            Filter = SohbetDosyasi.KaydetFiltresi,
            FileName = $"sohbet-{DateTime.Now:yyyy-MM-dd-HHmm}",
            DefaultExt = "json",
            AddExtension = true
        };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            SohbetDosyasi.Kaydet(pencere.FileName, _servis.Gecmis, _servis.Model);
            durumLabel.Text = $"Sohbet kaydedildi: {Path.GetFileName(pencere.FileName)} ({_servis.Gecmis.MesajSayisi} mesaj)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosya kaydedilemedi:\n" + ex.Message, "Sohbeti Kaydet",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void acButton_Click(object? sender, EventArgs e)
    {
        using var pencere = new OpenFileDialog
        {
            Title = "Sohbet Aç",
            Filter = SohbetDosyasi.DosyaFiltresi
        };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;

        SohbetKaydi kayit;
        try
        {
            kayit = SohbetDosyasi.Yukle(pencere.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, "Sohbet açılamadı:\n" + ex.Message, "Sohbet Aç",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (!_servis.Gecmis.BosMu && MessageBox.Show(this,
                "Şu anki sohbet kapanacak ve dosyadaki sohbet yüklenecek. Devam edilsin mi?",
                "Sohbet Aç", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SohbetiYukle(kayit, Path.GetFileName(pencere.FileName));
    }

    /// <summary>Dosyadan okunan sohbeti geçmişe, rol listesine ve model seçimine uygular.</summary>
    private void SohbetiYukle(SohbetKaydi kayit, string dosyaAdi)
    {
        _servis.Gecmis.Temizle();
        foreach (var mesaj in kayit.Mesajlar)
            _servis.Gecmis.Ekle(mesaj);

        // Rol: talimat hazır rollerden biriyle aynıysa onu seç, değilse "Özel talimat".
        string talimat = string.IsNullOrWhiteSpace(kayit.SistemTalimati) ? BotRolu.GenelAsistan.Talimat : kayit.SistemTalimati;
        var hazirRol = BotRolu.HazirRoller.FirstOrDefault(r => r.Talimat == talimat);
        _kodlaDegisiyor = true;
        if (hazirRol is not null)
        {
            rolComboBox.SelectedItem = hazirRol;
        }
        else
        {
            _ozelTalimat = talimat;
            rolComboBox.SelectedItem = BotRolu.OzelRolAdi;
        }
        _oncekiRolIndeksi = rolComboBox.SelectedIndex;
        _servis.Gecmis.SistemTalimati = talimat;

        // Model: dosyadaki model bu bilgisayarda varsa seçilir, yoksa mevcut model kullanılır.
        string modelNotu = "";
        if (!string.IsNullOrWhiteSpace(kayit.Model) && kayit.Model != _servis.Model)
        {
            if (modelComboBox.Items.Contains(kayit.Model))
            {
                modelComboBox.SelectedItem = kayit.Model;
                _servis.Model = kayit.Model;
            }
            else
            {
                modelNotu = $"  ·  '{kayit.Model}' bu bilgisayarda yok, {_servis.Model} ile devam ediliyor";
            }
        }
        _kodlaDegisiyor = false;

        EkraniGecmistenCiz();
        durumLabel.Text = $"Sohbet açıldı: {dosyaAdi} ({kayit.Mesajlar.Count} mesaj){modelNotu}";
        mesajTextBox.Focus();
    }

    // ---------------- Mesaj gönderme ----------------

    private async void gonderButton_Click(object? sender, EventArgs e) => await GonderAsync();

    private async void mesajTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        // Enter gönderir, Shift+Enter yeni satır açar.
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            await GonderAsync();
        }
    }

    private async Task GonderAsync()
    {
        string metin = mesajTextBox.Text.Trim();
        if (metin.Length == 0 || _iptal != null) return;

        // Komut: "/temizle" geçmişi siler, modele gönderilmez.
        if (metin.Equals("/temizle", StringComparison.OrdinalIgnoreCase))
        {
            mesajTextBox.Clear();
            GecmisiTemizle(onaySor: false);
            return;
        }

        mesajTextBox.Clear();
        var kullaniciBalonu = BalonEkle(new MesajBalonu(MesajRolu.Kullanici, metin, DateTime.Now));
        var yaziyorBalonu = BalonEkle(MesajBalonu.Yaziyor());

        CalisiyorModu(true);
        _iptal = new CancellationTokenSource();
        ChatHatasi? hata = null;

        try
        {
            Mesaj yanit = await _servis.GonderAsync(metin, _iptal.Token);
            BalonKaldir(yaziyorBalonu);
            BalonEkle(MesajBalonu.Olustur(yanit));

            string sure = _servis.SonYanitSuresi is TimeSpan s ? $" ({s.TotalSeconds:0.0} sn)" : "";
            durumLabel.Text = $"Yanıt alındı{sure}  ·  Geçmişte {_servis.Gecmis.MesajSayisi} mesaj";
        }
        catch (ChatHatasi h)
        {
            hata = h;
            // Servis yanıtsız kalan mesajı geçmişten geri aldı; ekrandan da kaldırıp
            // kullanıcı tekrar gönderebilsin diye metni kutuya geri koyuyoruz.
            BalonKaldir(yaziyorBalonu);
            BalonKaldir(kullaniciBalonu);
            mesajTextBox.Text = metin;
            mesajTextBox.SelectionStart = metin.Length;
        }
        finally
        {
            _iptal.Dispose();
            _iptal = null;
            CalisiyorModu(false);
        }

        // Mesaj kutusu, arayüz normale döndükten sonra gösterilir.
        if (hata is null) return;
        if (hata.Tur == ChatHataTuru.IptalEdildi)
        {
            durumLabel.Text = "İstek iptal edildi.";
            return;
        }

        durumLabel.Text = "Hata: " + hata.Message;
        MessageBox.Show(this, HataMesaji(hata), HataBasligi(hata.Tur),
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void iptalButton_Click(object? sender, EventArgs e) => _iptal?.Cancel();

    private static string HataBasligi(ChatHataTuru tur) => tur switch
    {
        ChatHataTuru.BaglantiYok => "Servise ulaşılamadı",
        ChatHataTuru.ZamanAsimi => "Zaman aşımı",
        ChatHataTuru.ModelBulunamadi => "Model bulunamadı",
        ChatHataTuru.GecersizIstek => "Geçersiz istek",
        _ => "Servis hatası"
    };

    private static string HataMesaji(ChatHatasi hata) => hata.Tur switch
    {
        ChatHataTuru.BaglantiYok => hata.Message +
            "\n\nOllama'yı Başlat menüsünden açıp birkaç saniye sonra tekrar deneyin.",
        ChatHataTuru.ZamanAsimi => hata.Message +
            "\n\nModel ilk kez yükleniyorsa bu normal olabilir; tekrar deneyin.",
        _ => hata.Message
    };

    // ---------------- Arayüz yardımcıları ----------------

    private void CalisiyorModu(bool calisiyor)
    {
        mesajTextBox.ReadOnly = calisiyor;
        gonderButton.Enabled = !calisiyor && mesajTextBox.Text.Trim().Length > 0;
        iptalButton.Enabled = calisiyor;
        ilerlemeBar.Visible = calisiyor;
        foreach (ToolStripItem oge in aracCubugu.Items) oge.Enabled = !calisiyor;
        UseWaitCursor = false;

        if (calisiyor)
        {
            _beklemeSuresi.Restart();
            durumLabel.Text = "Yanıt bekleniyor…";
            beklemeTimer.Start();
        }
        else
        {
            beklemeTimer.Stop();
            _beklemeSuresi.Stop();
            mesajTextBox.Focus();
        }
    }

    private void beklemeTimer_Tick(object? sender, EventArgs e) =>
        durumLabel.Text = $"Yanıt bekleniyor… {_beklemeSuresi.Elapsed.TotalSeconds:0} sn";

    private void mesajTextBox_TextChanged(object? sender, EventArgs e) =>
        gonderButton.Enabled = _iptal is null && mesajTextBox.Text.Trim().Length > 0;

    private int BalonGenisligi => sohbetPaneli.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;

    private MesajBalonu BalonEkle(MesajBalonu balon)
    {
        balon.Yerlestir(BalonGenisligi);
        sohbetPaneli.Controls.Add(balon);
        EnAltaKaydir();
        return balon;
    }

    /// <summary>Son balonu görünür alana getirir (yeni mesaj gelince sohbet aşağı kayar).</summary>
    private void EnAltaKaydir()
    {
        if (sohbetPaneli.Controls.Count == 0) return;
        sohbetPaneli.PerformLayout();
        sohbetPaneli.ScrollControlIntoView(sohbetPaneli.Controls[sohbetPaneli.Controls.Count - 1]);

        // Son balonun alt boşluğu da görünsün diye kaydırma çubuğunu tam en alta getir.
        var kaydirma = sohbetPaneli.VerticalScroll;
        if (kaydirma.Visible)
            sohbetPaneli.AutoScrollPosition = new Point(0, Math.Max(0, kaydirma.Maximum - kaydirma.LargeChange + 1));
    }

    private void BalonKaldir(MesajBalonu balon)
    {
        sohbetPaneli.Controls.Remove(balon);
        balon.Dispose();
    }

    /// <summary>Pencere boyutu değişince balonları yeni genişliğe göre yeniden yerleştirir.</summary>
    private void BalonlariYerlestir()
    {
        sohbetPaneli.SuspendLayout();
        foreach (var balon in sohbetPaneli.Controls.OfType<MesajBalonu>())
            balon.Yerlestir(BalonGenisligi);
        sohbetPaneli.ResumeLayout();
    }

    private void AnaForm_FormClosing(object? sender, FormClosingEventArgs e) => _iptal?.Cancel();
}
