using System.Speech.Recognition;

namespace SpeechApp
{
    public partial class Form1 : Form
    {
        private readonly MetinOkuyucu okuyucu = new MetinOkuyucu();
        private readonly KonusmaTanima tanima = new KonusmaTanima();
        private List<RecognizerInfo> tanimayicilar = new List<RecognizerInfo>();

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

        // STT kontrolleri
        private readonly ComboBox cmbTanimayici = new ComboBox();
        private readonly CheckBox chkHazirIfade = new CheckBox();
        private readonly Label lblDilNotu = new Label();
        private readonly ListView lstTaninan = new ListView();
        private readonly Button btnDinle = new Button();
        private readonly Button btnAktar = new Button();
        private readonly Button btnSttTemizle = new Button();
        private readonly Button btnKaydet = new Button();
        private readonly Label lblSttDurum = new Label();

        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblAktifIslem = new ToolStripStatusLabel();

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();

            okuyucu.DurumDegisti += () => ArayuzdeCalistir(DurumlariGuncelle);
            okuyucu.HataOlustu += mesaj => ArayuzdeCalistir(() =>
                MessageBox.Show(mesaj, "Okuma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error));

            tanima.MetinTanindi += (metin, guven) => ArayuzdeCalistir(() => TaninanMetniEkle(metin, guven));
            tanima.DurumDegisti += () => ArayuzdeCalistir(DurumlariGuncelle);
            tanima.HataOlustu += mesaj => ArayuzdeCalistir(() =>
                MessageBox.Show(mesaj, "Konuşma tanıma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error));

            FormClosing += (s, e) =>
            {
                tanima.Dispose();
                okuyucu.Dispose();
            };

            SesleriYukle();
            TanimayicilariYukle();
            DurumlariGuncelle();
        }

        private void ArayuzuOlustur()
        {
            Text = "Speech App - YMH219";
            ClientSize = new Size(1150, 600);
            MinimumSize = new Size(900, 480);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            TableLayoutPanel ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(6) };
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            ana.Controls.Add(TtsBolumuOlustur(), 0, 0);
            ana.Controls.Add(SttBolumuOlustur(), 1, 0);

            lblAktifIslem.Text = "Aktif işlem: yok";
            durumCubugu.Items.Add(lblAktifIslem);

            Controls.Add(ana);
            Controls.Add(durumCubugu);
        }

        private GroupBox TtsBolumuOlustur()
        {
            txtOkunacak.Dock = DockStyle.Fill;
            txtOkunacak.Font = new Font("Segoe UI", 11F);
            txtOkunacak.Text = "Merhaba! Bu metin Windows konuşma sentezleyicisi ile sesli okunuyor.";

            cmbSes.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSes.Width = 230;
            cmbSes.SelectedIndexChanged += CmbSes_SelectedIndexChanged;

            trkHiz.Minimum = -10;
            trkHiz.Maximum = 10;
            trkHiz.Value = 0;
            trkHiz.TickFrequency = 5;
            trkHiz.Width = 150;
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

            DurumEtiketiHazirla(lblTtsDurum);

            FlowLayoutPanel butonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            butonlar.Controls.AddRange(new Control[] { btnOku, btnDuraklat, btnDurdur, btnTemizle, lblTtsDurum });

            TableLayoutPanel ic = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            ic.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ic.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            ic.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ic.Controls.Add(ayarlar, 0, 0);
            ic.Controls.Add(txtOkunacak, 0, 1);
            ic.Controls.Add(butonlar, 0, 2);

            GroupBox grp = new GroupBox { Text = "Metinden Sese (Text-to-Speech)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grp.Controls.Add(ic);
            return grp;
        }

        private GroupBox SttBolumuOlustur()
        {
            cmbTanimayici.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTanimayici.Width = 330;
            cmbTanimayici.SelectedIndexChanged += (s, e) => DilNotunuGuncelle();

            FlowLayoutPanel ayarlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            ayarlar.Controls.Add(new Label { Text = "Tanıyıcı:", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
            ayarlar.Controls.Add(cmbTanimayici);

            chkHazirIfade.Text = "Hazır ifade modu (daha isabetli)";
            chkHazirIfade.AutoSize = true;
            chkHazirIfade.Checked = true;
            chkHazirIfade.Margin = new Padding(3, 8, 3, 3);
            chkHazirIfade.CheckedChanged += (s, e) => DilNotunuGuncelle();
            ayarlar.Controls.Add(chkHazirIfade);

            lblDilNotu.MaximumSize = new System.Drawing.Size(530, 0);   // uzun not alt satıra geçsin
            lblDilNotu.AutoSize = true;
            lblDilNotu.Font = new Font("Segoe UI", 9F, FontStyle.Italic);
            lblDilNotu.Margin = new Padding(3, 0, 3, 6);

            lstTaninan.Dock = DockStyle.Fill;
            lstTaninan.View = View.Details;
            lstTaninan.FullRowSelect = true;
            lstTaninan.GridLines = true;
            lstTaninan.Columns.Add("Saat", 80);
            lstTaninan.Columns.Add("Tanınan Metin", 330);
            lstTaninan.Columns.Add("Güven", 70);

            btnDinle.AutoSize = true;
            btnDinle.Click += BtnDinle_Click;

            btnAktar.Text = "Okuma alanına aktar";
            btnAktar.AutoSize = true;
            btnAktar.Click += BtnAktar_Click;

            btnSttTemizle.Text = "Temizle";
            btnSttTemizle.AutoSize = true;
            btnSttTemizle.Click += (s, e) =>
            {
                lstTaninan.Items.Clear();
                DurumlariGuncelle();
            };

            btnKaydet.Text = "TXT Kaydet";
            btnKaydet.AutoSize = true;
            btnKaydet.Click += BtnKaydet_Click;

            DurumEtiketiHazirla(lblSttDurum);

            FlowLayoutPanel butonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            butonlar.Controls.AddRange(new Control[] { btnDinle, btnAktar, btnSttTemizle, btnKaydet, lblSttDurum });

            TableLayoutPanel ic = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            ic.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ic.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ic.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            ic.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ic.Controls.Add(ayarlar, 0, 0);
            ic.Controls.Add(lblDilNotu, 0, 1);
            ic.Controls.Add(lstTaninan, 0, 2);
            ic.Controls.Add(butonlar, 0, 3);

            GroupBox grp = new GroupBox { Text = "Sesten Metne (Speech-to-Text)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grp.Controls.Add(ic);
            return grp;
        }

        private static void DurumEtiketiHazirla(Label etiket)
        {
            etiket.AutoSize = false;
            etiket.Size = new Size(160, 32);
            etiket.TextAlign = ContentAlignment.MiddleCenter;
            etiket.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            etiket.ForeColor = Color.White;
            etiket.Margin = new Padding(12, 3, 3, 3);
        }

        // ---------- TTS ----------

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

        // ---------- STT ----------

        private void TanimayicilariYukle()
        {
            try
            {
                tanimayicilar = KonusmaTanima.KuruluTanimayicilar();
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is PlatformNotSupportedException)
            {
                tanimayicilar = new List<RecognizerInfo>();
            }

            foreach (RecognizerInfo t in tanimayicilar)
                cmbTanimayici.Items.Add($"{t.Culture.Name} - {t.Culture.DisplayName}");

            if (tanimayicilar.Count == 0)
            {
                cmbTanimayici.Items.Add("(kurulu tanıyıcı yok)");
                cmbTanimayici.SelectedIndex = 0;
                btnDinle.Enabled = false;
                lblDilNotu.Text = "Bu bilgisayarda konuşma tanıyıcı bulunamadı. Sesten metne özelliği kullanılamaz.";
                lblDilNotu.ForeColor = Color.Firebrick;
                return;
            }

            // Önce Türkçe, yoksa İngilizce (ABD), o da yoksa ilk tanıyıcı
            int secim = tanimayicilar.FindIndex(t => t.Culture.Name.StartsWith("tr"));
            if (secim < 0) secim = tanimayicilar.FindIndex(t => t.Culture.Name == "en-US");
            if (secim < 0) secim = 0;
            cmbTanimayici.SelectedIndex = secim;
        }

        private void DilNotunuGuncelle()
        {
            int i = cmbTanimayici.SelectedIndex;
            if (i < 0 || i >= tanimayicilar.Count) return;

            RecognizerInfo t = tanimayicilar[i];
            if (t.Culture.Name.StartsWith("tr"))
            {
                lblDilNotu.Text = "Türkçe tanıyıcı seçili.";
                lblDilNotu.ForeColor = Color.SeaGreen;
            }
            else
            {
                lblDilNotu.Text = $"Not: Windows'ta Türkçe masaüstü konuşma tanıyıcısı yok. Seçili dil: {t.Culture.DisplayName}, bu dilde konuşun.";
                lblDilNotu.ForeColor = Color.DarkOrange;
            }

            if (chkHazirIfade.Checked)
                lblDilNotu.Text += "\nSöylenebilecek ifadeler: " + string.Join(", ", KonusmaTanima.HazirIfadeler);
        }

        private void BtnDinle_Click(object? sender, EventArgs e)
        {
            if (tanima.Dinliyor)
            {
                tanima.Durdur();
                return;
            }

            int i = cmbTanimayici.SelectedIndex;
            if (i < 0 || i >= tanimayicilar.Count) return;

            try
            {
                tanima.Baslat(tanimayicilar[i], !chkHazirIfade.Checked);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is PlatformNotSupportedException)
            {
                MessageBox.Show("Mikrofon kullanılamıyor. Bir mikrofonun bağlı olduğundan ve Windows " +
                                "Ayarlar > Gizlilik > Mikrofon bölümünde masaüstü uygulamalarına izin verildiğinden emin olun." +
                                $"\n\nAyrıntı: {ex.Message}",
                                "Mikrofon bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TaninanMetniEkle(string metin, float guven)
        {
            ListViewItem satir = new ListViewItem(DateTime.Now.ToString("HH:mm:ss"));
            satir.SubItems.Add(metin);
            satir.SubItems.Add($"%{guven * 100:0}");
            if (guven < 0.5f)
                satir.ForeColor = Color.Gray;   // düşük güvenli sonuçlar soluk gösterilir

            lstTaninan.Items.Add(satir);
            satir.EnsureVisible();
            DurumlariGuncelle();
        }

        private void BtnAktar_Click(object? sender, EventArgs e)
        {
            string metin = string.Join(" ", lstTaninan.Items.Cast<ListViewItem>().Select(s => s.SubItems[1].Text));
            if (metin == "") return;
            txtOkunacak.Text = metin;
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            if (lstTaninan.Items.Count == 0) return;

            using SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"taninan-metin-{DateTime.Now:yyyyMMdd-HHmm}.txt"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                using (StreamWriter yazici = new StreamWriter(dlg.FileName, false, System.Text.Encoding.UTF8))
                {
                    yazici.WriteLine($"Speech App - Tanınan metinler ({DateTime.Now:dd.MM.yyyy HH:mm})");
                    yazici.WriteLine();
                    foreach (ListViewItem s in lstTaninan.Items)
                        yazici.WriteLine($"[{s.Text}] ({s.SubItems[2].Text}) {s.SubItems[1].Text}");
                }
                MessageBox.Show("Tanınan metinler kaydedildi.", "Kaydedildi",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya kaydedilemedi.\n\nAyrıntı: {ex.Message}", "Kayıt hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------- Ortak durum ----------

        private void DurumlariGuncelle()
        {
            // TTS göstergesi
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
            bool okuyor = okuyucu.Durum != OkumaDurumu.Hazir;
            btnDuraklat.Enabled = okuyor;
            btnDurdur.Enabled = okuyor;

            // STT göstergesi
            if (tanima.Dinliyor)
            {
                lblSttDurum.Text = "● DİNLENİYOR";
                lblSttDurum.BackColor = Color.Firebrick;
                btnDinle.Text = "■ Dinlemeyi Durdur";
            }
            else
            {
                lblSttDurum.Text = "○ HAZIR";
                lblSttDurum.BackColor = Color.Gray;
                btnDinle.Text = "● Dinlemeyi Başlat";
            }
            cmbTanimayici.Enabled = !tanima.Dinliyor && tanimayicilar.Count > 0;
            chkHazirIfade.Enabled = !tanima.Dinliyor && tanimayicilar.Count > 0;

            bool kayitVar = lstTaninan.Items.Count > 0;
            btnAktar.Enabled = kayitVar;
            btnSttTemizle.Enabled = kayitVar;
            btnKaydet.Enabled = kayitVar;

            // Aktif işlem bilgisi
            List<string> islemler = new List<string>();
            if (okuyor) islemler.Add("metin okunuyor");
            if (tanima.Dinliyor) islemler.Add("mikrofon dinleniyor");
            lblAktifIslem.Text = islemler.Count == 0
                ? "Aktif işlem: yok"
                : "Aktif işlem: " + string.Join(" + ", islemler);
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