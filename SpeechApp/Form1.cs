namespace SpeechApp
{
    public partial class Form1 : Form
    {
        private readonly MetinOkuyucu okuyucu = new MetinOkuyucu();

        // TTS kontrolleri
        private readonly RichTextBox txtOkunacak = new RichTextBox();
        private readonly ComboBox cmbSes = new ComboBox();
        private readonly TrackBar trkHiz = new TrackBar();
        private readonly Label lblHiz = new Label();
        private readonly Button btnOku = new Button();
        private readonly Button btnDuraklat = new Button();
        private readonly Button btnDurdur = new Button();
        private readonly Button btnTemizle = new Button();
        private readonly Label lblTtsDurum = new Label();

        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblAktifIslem = new ToolStripStatusLabel();

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();

            okuyucu.DurumDegisti += () => ArayuzdeCalistir(TtsDurumunuGuncelle);
            okuyucu.HataOlustu += mesaj => ArayuzdeCalistir(() =>
                MessageBox.Show(mesaj, "Okuma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error));

            FormClosing += (s, e) => okuyucu.Dispose();

            SesleriYukle();
            TtsDurumunuGuncelle();
        }

        private void ArayuzuOlustur()
        {
            Text = "Speech App - YMH219";
            ClientSize = new Size(820, 560);
            MinimumSize = new Size(640, 420);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            txtOkunacak.Dock = DockStyle.Fill;
            txtOkunacak.Font = new Font("Segoe UI", 11F);
            txtOkunacak.Text = "Merhaba! Bu metin Windows konuşma sentezleyicisi ile sesli okunuyor.";

            cmbSes.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSes.Width = 260;
            cmbSes.SelectedIndexChanged += CmbSes_SelectedIndexChanged;

            trkHiz.Minimum = -10;
            trkHiz.Maximum = 10;
            trkHiz.Value = 0;
            trkHiz.TickFrequency = 5;
            trkHiz.Width = 160;
            trkHiz.ValueChanged += (s, e) =>
            {
                okuyucu.Hiz = trkHiz.Value;
                lblHiz.Text = $"Hız: {trkHiz.Value}";
            };

            lblHiz.Text = "Hız: 0";
            lblHiz.AutoSize = true;
            lblHiz.Margin = new Padding(3, 10, 3, 3);

            FlowLayoutPanel ayarlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            ayarlar.Controls.Add(new Label { Text = "Ses:", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
            ayarlar.Controls.AddRange(new Control[] { cmbSes, lblHiz, trkHiz });

            btnOku.Text = "▶ Oku";
            btnOku.AutoSize = true;
            btnOku.Click += BtnOku_Click;

            btnDuraklat.Text = "⏸ Duraklat";
            btnDuraklat.AutoSize = true;
            btnDuraklat.Click += (s, e) => okuyucu.DuraklatDevamEt();

            btnDurdur.Text = "■ Durdur";
            btnDurdur.AutoSize = true;
            btnDurdur.Click += (s, e) => okuyucu.Durdur();

            btnTemizle.Text = "Temizle";
            btnTemizle.AutoSize = true;
            btnTemizle.Click += (s, e) =>
            {
                okuyucu.Durdur();
                txtOkunacak.Clear();
                txtOkunacak.Focus();
            };

            lblTtsDurum.AutoSize = false;
            lblTtsDurum.Size = new Size(170, 32);
            lblTtsDurum.TextAlign = ContentAlignment.MiddleCenter;
            lblTtsDurum.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblTtsDurum.ForeColor = Color.White;
            lblTtsDurum.Margin = new Padding(12, 3, 3, 3);

            FlowLayoutPanel butonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            butonlar.Controls.AddRange(new Control[] { btnOku, btnDuraklat, btnDurdur, btnTemizle, lblTtsDurum });

            TableLayoutPanel ttsIc = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            ttsIc.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ttsIc.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            ttsIc.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ttsIc.Controls.Add(ayarlar, 0, 0);
            ttsIc.Controls.Add(txtOkunacak, 0, 1);
            ttsIc.Controls.Add(butonlar, 0, 2);

            GroupBox grpTts = new GroupBox { Text = "Metinden Sese (Text-to-Speech)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpTts.Controls.Add(ttsIc);

            lblAktifIslem.Text = "Aktif işlem: yok";
            durumCubugu.Items.Add(lblAktifIslem);

            Controls.Add(grpTts);
            Controls.Add(durumCubugu);
        }

        private void SesleriYukle()
        {
            List<string> sesler = okuyucu.KuruluSesler();
            cmbSes.Items.AddRange(sesler.ToArray());

            if (sesler.Count == 0)
            {
                btnOku.Enabled = false;
                MessageBox.Show("Bu bilgisayarda kurulu bir konuşma sesi bulunamadı. Metin okuma kullanılamaz.",
                                "Ses bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Türkçe ses varsa (ör. Microsoft Tolga) onu seç, yoksa ilk sesi seç
            int turkce = sesler.FindIndex(s => s.Contains("Tolga") || s.Contains("Turkish") || s.Contains("Türk"));
            cmbSes.SelectedIndex = turkce >= 0 ? turkce : 0;
        }

        private void CmbSes_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbSes.SelectedItem is string ses)
                okuyucu.SesSec(ses);
        }

        private void BtnOku_Click(object? sender, EventArgs e)
        {
            string metin = txtOkunacak.Text.Trim();
            if (metin == "")
            {
                MessageBox.Show("Okunacak bir metin yazın.", "Metin yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                okuyucu.Oku(metin);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Metin okunamadı. Ses aygıtını kontrol edin.\n\nAyrıntı: {ex.Message}",
                                "Okuma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Okuma durumuna göre göstergeyi ve butonları günceller
        private void TtsDurumunuGuncelle()
        {
            switch (okuyucu.Durum)
            {
                case OkumaDurumu.Okuyor:
                    lblTtsDurum.Text = "● OKUNUYOR";
                    lblTtsDurum.BackColor = Color.SeaGreen;
                    btnDuraklat.Text = "⏸ Duraklat";
                    break;
                case OkumaDurumu.Duraklatildi:
                    lblTtsDurum.Text = "⏸ DURAKLATILDI";
                    lblTtsDurum.BackColor = Color.DarkOrange;
                    btnDuraklat.Text = "▶ Devam Et";
                    break;
                default:
                    lblTtsDurum.Text = "○ HAZIR";
                    lblTtsDurum.BackColor = Color.Gray;
                    btnDuraklat.Text = "⏸ Duraklat";
                    break;
            }

            bool calisiyor = okuyucu.Durum != OkumaDurumu.Hazir;
            btnDuraklat.Enabled = calisiyor;
            btnDurdur.Enabled = calisiyor;
            lblAktifIslem.Text = calisiyor ? "Aktif işlem: metin okunuyor" : "Aktif işlem: yok";
        }

        // Konuşma kütüphanesinin olayları farklı bir iş parçacığından gelebilir;
        // arayüz kontrolleri yalnızca arayüz iş parçacığında güncellenmelidir
        private void ArayuzdeCalistir(Action islem)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
                BeginInvoke(islem);
            else
                islem();
        }
    }
}