namespace Chatbot;

partial class AnaForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        anaTablo = new TableLayoutPanel();
        sohbetPaneli = new FlowLayoutPanel();
        altTablo = new TableLayoutPanel();
        mesajTextBox = new TextBox();
        butonPaneli = new FlowLayoutPanel();
        gonderButton = new Button();
        iptalButton = new Button();
        statusStrip = new StatusStrip();
        durumLabel = new ToolStripStatusLabel();
        ilerlemeBar = new ToolStripProgressBar();
        modelLabel = new ToolStripStatusLabel();
        beklemeTimer = new System.Windows.Forms.Timer(components);
        anaTablo.SuspendLayout();
        altTablo.SuspendLayout();
        butonPaneli.SuspendLayout();
        statusStrip.SuspendLayout();
        SuspendLayout();
        //
        // anaTablo
        //
        anaTablo.ColumnCount = 1;
        anaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        anaTablo.Controls.Add(sohbetPaneli, 0, 0);
        anaTablo.Controls.Add(altTablo, 0, 1);
        anaTablo.Dock = DockStyle.Fill;
        anaTablo.Location = new Point(0, 0);
        anaTablo.Name = "anaTablo";
        anaTablo.RowCount = 2;
        anaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        anaTablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        anaTablo.Size = new Size(820, 618);
        anaTablo.TabIndex = 0;
        //
        // sohbetPaneli
        //
        sohbetPaneli.AutoScroll = true;
        sohbetPaneli.BackColor = Color.FromArgb(240, 242, 245);
        sohbetPaneli.Dock = DockStyle.Fill;
        sohbetPaneli.FlowDirection = FlowDirection.TopDown;
        sohbetPaneli.Location = new Point(0, 0);
        sohbetPaneli.Margin = new Padding(0);
        sohbetPaneli.Name = "sohbetPaneli";
        sohbetPaneli.Padding = new Padding(0, 8, 0, 8);
        sohbetPaneli.Size = new Size(820, 522);
        sohbetPaneli.TabIndex = 0;
        sohbetPaneli.WrapContents = false;
        //
        // altTablo
        //
        altTablo.ColumnCount = 2;
        altTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        altTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        altTablo.Controls.Add(mesajTextBox, 0, 0);
        altTablo.Controls.Add(butonPaneli, 1, 0);
        altTablo.Dock = DockStyle.Fill;
        altTablo.Location = new Point(0, 522);
        altTablo.Margin = new Padding(0);
        altTablo.Name = "altTablo";
        altTablo.Padding = new Padding(8);
        altTablo.RowCount = 1;
        altTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        altTablo.Size = new Size(820, 96);
        altTablo.TabIndex = 1;
        //
        // mesajTextBox
        //
        mesajTextBox.AcceptsReturn = true;
        mesajTextBox.Dock = DockStyle.Fill;
        mesajTextBox.Font = new Font("Segoe UI", 10.5F);
        mesajTextBox.Location = new Point(11, 11);
        mesajTextBox.MaxLength = 4000;
        mesajTextBox.Multiline = true;
        mesajTextBox.Name = "mesajTextBox";
        mesajTextBox.PlaceholderText = "Mesajınızı yazın…  (Enter: gönder, Shift+Enter: yeni satır)";
        mesajTextBox.ScrollBars = ScrollBars.Vertical;
        mesajTextBox.Size = new Size(678, 74);
        mesajTextBox.TabIndex = 0;
        mesajTextBox.TextChanged += mesajTextBox_TextChanged;
        mesajTextBox.KeyDown += mesajTextBox_KeyDown;
        //
        // butonPaneli
        //
        butonPaneli.Controls.Add(gonderButton);
        butonPaneli.Controls.Add(iptalButton);
        butonPaneli.Dock = DockStyle.Fill;
        butonPaneli.FlowDirection = FlowDirection.TopDown;
        butonPaneli.Location = new Point(695, 11);
        butonPaneli.Name = "butonPaneli";
        butonPaneli.Size = new Size(114, 74);
        butonPaneli.TabIndex = 1;
        butonPaneli.WrapContents = false;
        //
        // gonderButton
        //
        gonderButton.BackColor = Color.FromArgb(37, 99, 235);
        gonderButton.Enabled = false;
        gonderButton.FlatStyle = FlatStyle.Flat;
        gonderButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        gonderButton.ForeColor = Color.White;
        gonderButton.Location = new Point(3, 3);
        gonderButton.Name = "gonderButton";
        gonderButton.Size = new Size(106, 36);
        gonderButton.TabIndex = 0;
        gonderButton.Text = "Gönder ➤";
        gonderButton.UseVisualStyleBackColor = false;
        gonderButton.Click += gonderButton_Click;
        //
        // iptalButton
        //
        iptalButton.Enabled = false;
        iptalButton.Location = new Point(3, 45);
        iptalButton.Name = "iptalButton";
        iptalButton.Size = new Size(106, 28);
        iptalButton.TabIndex = 1;
        iptalButton.Text = "İptal";
        iptalButton.UseVisualStyleBackColor = true;
        iptalButton.Click += iptalButton_Click;
        //
        // statusStrip
        //
        statusStrip.Items.AddRange(new ToolStripItem[] { durumLabel, ilerlemeBar, modelLabel });
        statusStrip.Location = new Point(0, 618);
        statusStrip.Name = "statusStrip";
        statusStrip.Size = new Size(820, 24);
        statusStrip.TabIndex = 1;
        //
        // durumLabel
        //
        durumLabel.Name = "durumLabel";
        durumLabel.Size = new Size(600, 18);
        durumLabel.Spring = true;
        durumLabel.Text = "Hazır";
        durumLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // ilerlemeBar
        //
        ilerlemeBar.MarqueeAnimationSpeed = 30;
        ilerlemeBar.Name = "ilerlemeBar";
        ilerlemeBar.Size = new Size(100, 16);
        ilerlemeBar.Style = ProgressBarStyle.Marquee;
        ilerlemeBar.Visible = false;
        //
        // modelLabel
        //
        modelLabel.ForeColor = Color.DimGray;
        modelLabel.Name = "modelLabel";
        modelLabel.Size = new Size(120, 18);
        modelLabel.Text = "Model";
        //
        // beklemeTimer
        //
        beklemeTimer.Interval = 1000;
        beklemeTimer.Tick += beklemeTimer_Tick;
        //
        // AnaForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(820, 642);
        Controls.Add(anaTablo);
        Controls.Add(statusStrip);
        MinimumSize = new Size(520, 420);
        Name = "AnaForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 Chatbot";
        FormClosing += AnaForm_FormClosing;
        Shown += AnaForm_Shown;
        anaTablo.ResumeLayout(false);
        altTablo.ResumeLayout(false);
        altTablo.PerformLayout();
        butonPaneli.ResumeLayout(false);
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TableLayoutPanel anaTablo;
    private FlowLayoutPanel sohbetPaneli;
    private TableLayoutPanel altTablo;
    private TextBox mesajTextBox;
    private FlowLayoutPanel butonPaneli;
    private Button gonderButton;
    private Button iptalButton;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel durumLabel;
    private ToolStripProgressBar ilerlemeBar;
    private ToolStripStatusLabel modelLabel;
    private System.Windows.Forms.Timer beklemeTimer;
}
