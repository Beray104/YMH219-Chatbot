using System.Drawing.Drawing2D;
using Chatbot.Modeller;

namespace Chatbot.Arayuz;

/// <summary>
/// Sohbet ekranındaki tek bir konuşma balonu. Kullanıcının mesajları sağda mavi,
/// botun yanıtları solda beyaz çizilir. Boyutunu metne ve pencere genişliğine göre kendisi hesaplar.
/// </summary>
public class MesajBalonu : Control
{
    private const int IcBosluk = 12;
    private const int KoseYaricapi = 14;
    private const int KenarBoslugu = 10;
    private const TextFormatFlags MetinAyari =
        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;

    private static readonly Color KullaniciRengi = Color.FromArgb(37, 99, 235);
    private static readonly Color BotRengi = Color.White;
    private static readonly Color BotKenarRengi = Color.FromArgb(220, 224, 230);

    private readonly Font _baslikFontu;
    private Rectangle _baslikAlani;
    private Rectangle _metinAlani;

    public MesajRolu Rol { get; }
    public DateTime Zaman { get; }

    /// <summary>"Yazıyor..." gibi geçici balonlar için: geçmişe ait değildir, soluk ve italik çizilir.</summary>
    public bool Gecici { get; }

    public MesajBalonu(MesajRolu rol, string metin, DateTime zaman, bool gecici = false)
    {
        Rol = rol;
        Zaman = zaman;
        Gecici = gecici;
        Text = metin;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = new Font("Segoe UI", 10.5f, gecici ? FontStyle.Italic : FontStyle.Regular);
        _baslikFontu = new Font("Segoe UI", 8f, FontStyle.Bold);

        if (!gecici)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Kopyala", null, (_, _) => Clipboard.SetText(Text));
            ContextMenuStrip = menu;
        }
    }

    /// <summary>Geçmişteki bir mesajdan balon oluşturur.</summary>
    public static MesajBalonu Olustur(Mesaj mesaj) => new(mesaj.Rol, mesaj.Icerik, mesaj.Zaman);

    /// <summary>Bot yanıtı beklenirken gösterilen geçici balon.</summary>
    public static MesajBalonu Yaziyor() => new(MesajRolu.Asistan, "Yazıyor…", DateTime.Now, gecici: true);

    public bool KullaniciMi => Rol == MesajRolu.Kullanici;

    private string Baslik => (KullaniciMi ? "Sen" : "Bot") + "  ·  " + Zaman.ToString("HH:mm");

    /// <summary>
    /// Balonun genişliğini (en fazla pencerenin %75'i) ve yüksekliğini metne göre ayarlar,
    /// kullanıcı mesajlarını sola boşluk vererek sağa yaslar.
    /// </summary>
    public void Yerlestir(int kapsayiciGenisligi)
    {
        int enFazla = Math.Max(180, (int)(kapsayiciGenisligi * 0.75));
        int metinGenisligi = enFazla - 2 * IcBosluk;

        Size metin = TextRenderer.MeasureText(Text, Font, new Size(metinGenisligi, int.MaxValue), MetinAyari);
        Size baslik = TextRenderer.MeasureText(Baslik, _baslikFontu);

        int genislik = Math.Min(enFazla, Math.Max(metin.Width, baslik.Width) + 2 * IcBosluk);
        int yukseklik = IcBosluk + baslik.Height + 4 + metin.Height + IcBosluk;

        _baslikAlani = new Rectangle(IcBosluk, IcBosluk, genislik - 2 * IcBosluk, baslik.Height);
        _metinAlani = new Rectangle(IcBosluk, _baslikAlani.Bottom + 4, genislik - 2 * IcBosluk, metin.Height);
        Size = new Size(genislik, yukseklik);

        int sol = KullaniciMi ? kapsayiciGenisligi - genislik - KenarBoslugu : KenarBoslugu;
        Margin = new Padding(Math.Max(KenarBoslugu, sol), 5, KenarBoslugu, 5);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var alan = new Rectangle(0, 0, Width - 1, Height - 1);
        using var yol = YuvarlakDikdortgen(alan, KoseYaricapi);
        using var firca = new SolidBrush(KullaniciMi ? KullaniciRengi : BotRengi);
        g.FillPath(firca, yol);
        if (!KullaniciMi)
        {
            using var kalem = new Pen(BotKenarRengi);
            g.DrawPath(kalem, yol);
        }

        Color yaziRengi = KullaniciMi ? Color.White : (Gecici ? Color.Gray : Color.FromArgb(30, 30, 30));
        Color baslikRengi = KullaniciMi ? Color.FromArgb(200, 220, 255) : Color.FromArgb(120, 120, 130);

        TextRenderer.DrawText(g, Baslik, _baslikFontu, _baslikAlani, baslikRengi, TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, Text, Font, _metinAlani, yaziRengi, MetinAyari);
    }

    private static GraphicsPath YuvarlakDikdortgen(Rectangle r, int yaricap)
    {
        int cap = yaricap * 2;
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, cap, cap, 180, 90);
        yol.AddArc(r.Right - cap, r.Y, cap, cap, 270, 90);
        yol.AddArc(r.Right - cap, r.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(r.X, r.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            ContextMenuStrip?.Dispose();
        }
        base.Dispose(disposing);
    }
}
