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

    public AnaForm(string[] argumanlar)
    {
        InitializeComponent();

        // Komut satırı: --api <adres> --model <ad>  (ör. çevrimdışı hata testi için)
        _servis = new ChatServisi(
            adres: ArgumanDegeri(argumanlar, "--api"),
            model: ArgumanDegeri(argumanlar, "--model"));

        modelLabel.Text = $"Model: {_servis.Model}  ·  {_servis.Adres}";
        sohbetPaneli.ClientSizeChanged += (_, _) => BalonlariYerlestir();
    }

    private static string? ArgumanDegeri(string[] argumanlar, string ad)
    {
        int i = Array.IndexOf(argumanlar, ad);
        return i >= 0 && i + 1 < argumanlar.Length ? argumanlar[i + 1] : null;
    }

    private void AnaForm_Shown(object? sender, EventArgs e)
    {
        // Karşılama balonu yalnızca ekranda görünür; geçmişe eklenmez, modele gönderilmez.
        BalonEkle(new MesajBalonu(MesajRolu.Asistan,
            "Merhaba! Ben bilgisayarınızda çalışan yerel bir dil modeliyim. Bana bir şey sorabilirsiniz.",
            DateTime.Now));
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
        // En alta kaydır ki son mesaj alt boşluğuyla birlikte tamamen görünsün.
        sohbetPaneli.AutoScrollPosition = new Point(0, sohbetPaneli.DisplayRectangle.Height);
        return balon;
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
