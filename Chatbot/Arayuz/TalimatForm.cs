namespace Chatbot.Arayuz;

/// <summary>
/// Bota verilecek sistem talimatını (rolü) düzenlemek için küçük bir pencere.
/// </summary>
public class TalimatForm : Form
{
    private readonly TextBox _talimatTextBox;

    /// <summary>Kullanıcının yazdığı talimat (Tamam'a basıldıysa).</summary>
    public string Talimat => _talimatTextBox.Text.Trim();

    public TalimatForm(string mevcutTalimat)
    {
        Text = "Sistem Talimatı";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 300);
        Font = new Font("Segoe UI", 9.5f);

        // Yerleşim TableLayoutPanel ile yapılır: açıklama kendi yüksekliğini alır,
        // talimat kutusu kalan alanı doldurur, butonlar en altta sağa yaslanır.
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            ColumnCount = 1,
            RowCount = 3
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var aciklama = new Label
        {
            Text = "Bu metin her istekte modele \"system\" mesajı olarak gönderilir ve botun nasıl " +
                   "davranacağını belirler. Ör: \"Sen bir ders asistanısın, kısa ve Türkçe yanıt ver.\"",
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(3, 0, 3, 8)
        };
        tablo.SizeChanged += (_, _) => aciklama.MaximumSize = new Size(tablo.ClientSize.Width - 26, 0);

        _talimatTextBox = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            AcceptsReturn = true,
            MaxLength = 2000,
            Text = mevcutTalimat,
            Dock = DockStyle.Fill
        };

        var tamamButton = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Size = new Size(90, 30) };
        var iptalButton = new Button { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Size = new Size(90, 30) };
        var butonlar = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 8, 0, 0)
        };
        butonlar.Controls.Add(iptalButton);
        butonlar.Controls.Add(tamamButton);

        tablo.Controls.Add(aciklama, 0, 0);
        tablo.Controls.Add(_talimatTextBox, 0, 1);
        tablo.Controls.Add(butonlar, 0, 2);
        Controls.Add(tablo);
        AcceptButton = null; // Enter talimat kutusunda yeni satır açsın
        CancelButton = iptalButton;

        FormClosing += (_, e) =>
        {
            if (DialogResult == DialogResult.OK && Talimat.Length == 0)
            {
                MessageBox.Show(this, "Talimat boş olamaz. Talimat istemiyorsanız \"Genel asistan\" rolünü seçin.",
                    "Sistem Talimatı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                e.Cancel = true;
            }
        };
    }
}
