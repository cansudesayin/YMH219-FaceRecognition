using OpenCvSharp.Extensions;
using Cv2 = OpenCvSharp.Cv2;
using FlipMode = OpenCvSharp.FlipMode;
using ImreadModes = OpenCvSharp.ImreadModes;
using InterpolationFlags = OpenCvSharp.InterpolationFlags;
using Mat = OpenCvSharp.Mat;
using OpenCVException = OpenCvSharp.OpenCVException;
using Rect = OpenCvSharp.Rect;

namespace FaceRecognition
{
    public partial class Form1 : Form
    {
        private const int OrnekSayisi = 15;   // kameradan bir seferde kaydedilecek örnek sayısı

        private readonly Kamera kamera = new Kamera();
        private readonly OrnekDeposu depo = new OrnekDeposu();
        private readonly YuzTanima tanima = new YuzTanima();
        private YuzAlgilayici? algilayici;
        private readonly System.Windows.Forms.Timer kareZamanlayici = new System.Windows.Forms.Timer();

        // Kaynak
        private readonly PictureBox resim = new PictureBox();
        private readonly Button btnKamera = new Button();
        private readonly Button btnGorselSec = new Button();
        private readonly Label lblKaynakDurum = new Label();
        private readonly CheckBox chkBulaniklastir = new CheckBox();

        // Eğitim
        private readonly TextBox txtEtiket = new TextBox();
        private readonly Button btnOrnekKaydet = new Button();
        private readonly ProgressBar prgOrnek = new ProgressBar();
        private readonly ListBox lstEtiketler = new ListBox();
        private readonly Button btnEgit = new Button();
        private readonly Button btnEtiketSil = new Button();
        private readonly Button btnKlasorAc = new Button();

        // Sonuç
        private readonly Label lblSonuc = new Label();
        private readonly Label lblModelDurum = new Label();

        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblDurum = new ToolStripStatusLabel();

        private Mat? sonGoruntu;      // ekranda gösterilen son görüntü
        private bool resimModu;       // dosyadan seçilmiş bir resim mi gösteriliyor
        private int bosKareSayisi;

        private string kayitEtiketi = "";
        private int kaydedilecekOrnek;   // kameradan kaydedilecek kalan örnek sayısı
        private int kareSayaci;
        private readonly List<string> etiketListesi = new List<string>();

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();

            kareZamanlayici.Interval = 33;   // yaklaşık 30 kare/sn
            kareZamanlayici.Tick += KareZamanlayici_Tick;

            FormClosing += (s, e) =>
            {
                kareZamanlayici.Stop();
                kamera.Dispose();
                tanima.Dispose();
                algilayici?.Dispose();
                sonGoruntu?.Dispose();
            };

            Shown += (s, e) =>
            {
                ModeliYukle();
                EtiketleriListele();
                ModeliEgit(bilgiGoster: false);
            };
        }

        // ---------- Arayüz ----------

        private void ArayuzuOlustur()
        {
            Text = "Yüz Algılama ve Tanıma - YMH219";
            ClientSize = new System.Drawing.Size(1150, 740);
            MinimumSize = new System.Drawing.Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            resim.Dock = DockStyle.Fill;
            resim.SizeMode = PictureBoxSizeMode.Zoom;
            resim.BackColor = Color.FromArgb(30, 30, 30);

            // Kaynak
            btnKamera.Size = new System.Drawing.Size(130, 34);
            btnKamera.Click += BtnKamera_Click;

            btnGorselSec.Text = "Görüntü Seç...";
            btnGorselSec.Size = new System.Drawing.Size(130, 34);
            btnGorselSec.Click += BtnGorselSec_Click;

            lblKaynakDurum.AutoSize = false;
            lblKaynakDurum.Size = new System.Drawing.Size(265, 30);
            lblKaynakDurum.TextAlign = ContentAlignment.MiddleCenter;
            lblKaynakDurum.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblKaynakDurum.ForeColor = Color.White;

            chkBulaniklastir.Text = "Yüzleri bulanıklaştır (gizlilik)";
            chkBulaniklastir.AutoSize = true;
            chkBulaniklastir.CheckedChanged += (s, e) =>
            {
                if (resimModu && sonGoruntu != null)
                    GoruntuyuIsle(sonGoruntu);   // seçili resmi yeniden çiz
            };

            // Eğitim
            Label lblEtiket = new Label { Text = "Etiket (kişi adı):", AutoSize = true, Margin = new Padding(3, 3, 3, 0) };
            txtEtiket.Width = 265;
            txtEtiket.PlaceholderText = "ör. Cans";

            btnOrnekKaydet.Text = $"Örnek Kaydet ({OrnekSayisi} kare)";
            btnOrnekKaydet.Size = new System.Drawing.Size(265, 34);
            btnOrnekKaydet.Click += BtnOrnekKaydet_Click;

            prgOrnek.Size = new System.Drawing.Size(265, 12);
            prgOrnek.Maximum = OrnekSayisi;

            Label lblKayitli = new Label { Text = "Kayıtlı etiketler:", AutoSize = true, Margin = new Padding(3, 6, 3, 0) };
            lstEtiketler.Size = new System.Drawing.Size(265, 110);
            lstEtiketler.SelectedIndexChanged += (s, e) => btnEtiketSil.Enabled = lstEtiketler.SelectedIndex >= 0;

            btnEgit.Text = "Modeli Eğit";
            btnEgit.Size = new System.Drawing.Size(95, 32);
            btnEgit.Click += (s, e) => ModeliEgit(bilgiGoster: true);

            btnEtiketSil.Text = "Etiketi Sil";
            btnEtiketSil.Size = new System.Drawing.Size(85, 32);
            btnEtiketSil.Enabled = false;
            btnEtiketSil.Click += BtnEtiketSil_Click;

            btnKlasorAc.Text = "Klasör";
            btnKlasorAc.Size = new System.Drawing.Size(70, 32);
            btnKlasorAc.Click += BtnKlasorAc_Click;

            // Sonuç
            lblSonuc.AutoSize = false;
            lblSonuc.Size = new System.Drawing.Size(265, 90);
            lblSonuc.TextAlign = ContentAlignment.MiddleCenter;
            lblSonuc.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblSonuc.BorderStyle = BorderStyle.FixedSingle;
            lblSonuc.BackColor = Color.White;
            lblSonuc.Text = "-";

            lblModelDurum.AutoSize = false;
            lblModelDurum.Size = new System.Drawing.Size(265, 44);
            lblModelDurum.Font = new Font("Segoe UI", 9F, FontStyle.Italic);
            lblModelDurum.ForeColor = Color.DimGray;

            FlowLayoutPanel sag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 345,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(6)
            };
            sag.Controls.Add(Grup("Kaynak", 150, Satir(btnKamera, btnGorselSec), lblKaynakDurum, chkBulaniklastir));
            sag.Controls.Add(Grup("Eğitim (örnek ekleme)", 345, lblEtiket, txtEtiket, btnOrnekKaydet, prgOrnek,
                                  lblKayitli, lstEtiketler, Satir(btnEgit, btnEtiketSil, btnKlasorAc)));
            sag.Controls.Add(Grup("Tanıma Sonucu", 180, lblSonuc, lblModelDurum));

            lblDurum.Text = "Hazır";
            durumCubugu.Items.Add(lblDurum);

            Controls.Add(resim);
            Controls.Add(sag);
            Controls.Add(durumCubugu);

            KaynakDurumunuGuncelle();
        }

        private static GroupBox Grup(string baslik, int yukseklik, params Control[] kontroller)
        {
            FlowLayoutPanel ic = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            ic.Controls.AddRange(kontroller);
            GroupBox grp = new GroupBox { Text = baslik, Width = 325, Height = yukseklik, Padding = new Padding(8) };
            grp.Controls.Add(ic);
            return grp;
        }

        private static FlowLayoutPanel Satir(params Control[] kontroller)
        {
            FlowLayoutPanel satir = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            foreach (Control kontrol in kontroller) kontrol.AutoSize = true;
            satir.Controls.AddRange(kontroller);
            return satir;
        }

        // ---------- Model ve kaynaklar ----------

        // Haar Cascade model dosyasını yükler; yoksa kullanıcıyı uyarır
        private void ModeliYukle()
        {
            try
            {
                algilayici = new YuzAlgilayici();
                DurumYaz("Yüz algılama modeli yüklendi. Kamerayı başlatın veya bir görüntü seçin.");
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException || ex is OpenCVException)
            {
                algilayici = null;
                btnKamera.Enabled = false;
                btnGorselSec.Enabled = false;
                btnOrnekKaydet.Enabled = false;
                DurumYaz("Model dosyası yok: yüz algılama kullanılamaz.");
                MessageBox.Show($"{ex.Message}\n\n'{YuzAlgilayici.ModelDosyasi}' dosyasının uygulama klasöründe olduğundan emin olun.",
                                "Model dosyası bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKamera_Click(object? sender, EventArgs e)
        {
            if (kamera.Acik)
            {
                KamerayiDurdur();
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                kamera.Baslat(0);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is OpenCVException)
            {
                MessageBox.Show(ex.Message, "Kamera bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            resimModu = false;
            bosKareSayisi = 0;
            kareZamanlayici.Start();
            KaynakDurumunuGuncelle();
            DurumYaz("Kamera açık.");
        }

        private void KamerayiDurdur()
        {
            kareZamanlayici.Stop();
            kamera.Durdur();
            if (kaydedilecekOrnek > 0)
                OrnekKaydiniBitir();
            KaynakDurumunuGuncelle();
            DurumYaz("Kamera durduruldu.");
        }

        private void KareZamanlayici_Tick(object? sender, EventArgs e)
        {
            Mat? kare = kamera.KareAl();
            if (kare == null)
            {
                // Kamera açıldıktan hemen sonra birkaç kare boş gelebilir; uzun süre gelmezse kamerayı kapat
                if (++bosKareSayisi < 60) return;
                KamerayiDurdur();
                MessageBox.Show("Kameradan görüntü alınamıyor. Kamera bağlantısı kesilmiş olabilir.",
                                "Kamera hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            bosKareSayisi = 0;
            Cv2.Flip(kare, kare, FlipMode.Y);   // ayna görüntüsü (daha doğal görünür)
            GoruntuyuIsle(kare);
        }

        private void BtnGorselSec_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Görüntü seç",
                Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar|*.*"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            KamerayiDurdur();

            Mat goruntu;
            try
            {
                // Türkçe karakterli dosya yollarında sorun olmaması için dosya önce byte olarak okunur
                goruntu = Cv2.ImDecode(File.ReadAllBytes(dlg.FileName), ImreadModes.Color);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is OpenCVException || ex is ArgumentException)
            {
                MessageBox.Show($"Dosya okunamadı.\n\nAyrıntı: {ex.Message}", "Görüntü hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (goruntu.Empty())
            {
                goruntu.Dispose();
                MessageBox.Show("Seçilen dosya bir resim olarak açılamadı.", "Görüntü hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Çok büyük fotoğraflar küçültülür (algılama hızı için)
            if (goruntu.Width > 1280)
            {
                double oran = 1280.0 / goruntu.Width;
                Mat kucuk = new Mat();
                Cv2.Resize(goruntu, kucuk, new OpenCvSharp.Size(0, 0), oran, oran);
                goruntu.Dispose();
                goruntu = kucuk;
            }

            resimModu = true;
            GoruntuyuIsle(goruntu);
            KaynakDurumunuGuncelle();
            DurumYaz($"Görüntü: {Path.GetFileName(dlg.FileName)}");
        }

        // ---------- Algılama, tanıma ve gösterim ----------

        private void GoruntuyuIsle(Mat goruntu)
        {
            if (!ReferenceEquals(sonGoruntu, goruntu))
                sonGoruntu?.Dispose();
            sonGoruntu = goruntu;

            Rect[] yuzler = algilayici?.YuzleriBul(goruntu) ?? Array.Empty<Rect>();

            List<(Rect Bolge, Tahmin? Tahmin)> sonuclar = new List<(Rect, Tahmin?)>();
            foreach (Rect yuz in yuzler)
            {
                using Mat hazir = YuzAlgilayici.YuzuHazirla(goruntu, yuz);
                sonuclar.Add((yuz, tanima.Tani(hazir)));
            }

            if (kaydedilecekOrnek > 0 && !resimModu)
                OrnekKaydetAdimi(goruntu, yuzler);

            GoruntuyuGoster(goruntu, sonuclar);
            SonucuYaz(sonuclar);
        }

        // Görüntüyü Bitmap'e çevirir; yüzlerin etrafına dikdörtgen ve etiket çizer
        private void GoruntuyuGoster(Mat goruntu, List<(Rect Bolge, Tahmin? Tahmin)> sonuclar)
        {
            using Mat gosterim = goruntu.Clone();
            if (chkBulaniklastir.Checked)
            {
                foreach (var (bolge, _) in sonuclar)
                    Pikselle(gosterim, bolge);
            }

            Bitmap bmp = BitmapConverter.ToBitmap(gosterim);
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font yazi = new Font("Segoe UI", Math.Max(12, bmp.Width / 50f), FontStyle.Bold))
            {
                float kalinlik = Math.Max(2, bmp.Width / 300f);
                foreach (var (bolge, tahmin) in sonuclar)
                {
                    Color renk;
                    string metin;
                    if (tahmin == null)
                    {
                        renk = Color.Gold;          // model eğitilmemiş: sadece algılama
                        metin = "Yüz";
                    }
                    else if (tahmin.Taninan)
                    {
                        renk = Color.LimeGreen;
                        metin = $"{tahmin.Etiket} (%{tahmin.Guven:0})";
                    }
                    else
                    {
                        renk = Color.OrangeRed;
                        metin = "Bilinmiyor";
                    }

                    using Pen kalem = new Pen(renk, kalinlik);
                    using SolidBrush zemin = new SolidBrush(renk);
                    g.DrawRectangle(kalem, bolge.X, bolge.Y, bolge.Width, bolge.Height);
                    SizeF olcu = g.MeasureString(metin, yazi);
                    float y = Math.Max(0, bolge.Y - olcu.Height);
                    g.FillRectangle(zemin, bolge.X, y, olcu.Width, olcu.Height);
                    g.DrawString(metin, yazi, Brushes.Black, bolge.X, y);
                }
            }

            Image? eski = resim.Image;
            resim.Image = bmp;
            eski?.Dispose();
        }

        // Gizlilik için yüz bölgesini pikselleştirir (yalnızca ekranda gösterilen kopyada; tanımayı etkilemez)
        private static void Pikselle(Mat goruntu, Rect bolge)
        {
            Rect r = bolge.Intersect(new Rect(0, 0, goruntu.Width, goruntu.Height));
            if (r.Width <= 0 || r.Height <= 0) return;

            using Mat parca = new Mat(goruntu, r);
            using Mat kucuk = new Mat();
            Cv2.Resize(parca, kucuk, new OpenCvSharp.Size(8, 8), 0, 0, InterpolationFlags.Area);
            Cv2.Resize(kucuk, parca, parca.Size(), 0, 0, InterpolationFlags.Nearest);
        }

        private void SonucuYaz(List<(Rect Bolge, Tahmin? Tahmin)> sonuclar)
        {
            if (sonuclar.Count == 0)
            {
                lblSonuc.Text = "Yüz bulunamadı";
                lblSonuc.ForeColor = Color.Gray;
                return;
            }

            Tahmin? ilk = sonuclar[0].Tahmin;
            string metin;
            if (ilk == null)
            {
                metin = "Yüz algılandı\n(model eğitilmedi)";
                lblSonuc.ForeColor = Color.DarkGoldenrod;
            }
            else if (ilk.Taninan)
            {
                metin = $"{ilk.Etiket}\nGüven: %{ilk.Guven:0}";
                lblSonuc.ForeColor = Color.SeaGreen;
            }
            else
            {
                metin = $"Bilinmiyor\n(en yakın: {ilk.Etiket}, %{ilk.Guven:0})";
                lblSonuc.ForeColor = Color.OrangeRed;
            }

            if (sonuclar.Count > 1)
                metin += $"\n+{sonuclar.Count - 1} yüz daha";
            lblSonuc.Text = metin;
        }

        // ---------- Eğitim ----------

        private void BtnOrnekKaydet_Click(object? sender, EventArgs e)
        {
            string etiket = txtEtiket.Text.Trim();
            if (etiket == "")
            {
                MessageBox.Show("Önce bir etiket (kişi adı) yazın.", "Etiket yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtEtiket.Focus();
                return;
            }
            if (!OrnekDeposu.GecerliEtiket(etiket))
            {
                MessageBox.Show("Etikette \\ / : * ? \" < > | karakterleri kullanılamaz.", "Geçersiz etiket",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (algilayici == null) return;

            // Kamera açıksa sonraki karelerden otomatik olarak örnek toplanır
            if (kamera.Acik)
            {
                kayitEtiketi = etiket;
                kaydedilecekOrnek = OrnekSayisi;
                kareSayaci = 0;
                prgOrnek.Value = 0;
                btnOrnekKaydet.Enabled = false;
                DurumYaz($"'{etiket}' için örnekler kaydediliyor... Kameraya bakın, başınızı hafifçe çevirin.");
                return;
            }

            // Kamera kapalıysa gösterilen görüntüdeki yüz tek örnek olarak eklenir
            if (sonGoruntu == null)
            {
                MessageBox.Show("Önce kamerayı başlatın veya bir görüntü seçin.", "Görüntü yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Rect[] yuzler = algilayici.YuzleriBul(sonGoruntu);
            if (yuzler.Length != 1)
            {
                MessageBox.Show($"Örnek eklemek için görüntüde tek bir yüz olmalı (bulunan: {yuzler.Length}).",
                                "Örnek eklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? hata = OrnegiKaydet(etiket, sonGoruntu, yuzler[0]);
            if (hata != null)
            {
                MessageBox.Show($"Örnek kaydedilemedi.\n\nAyrıntı: {hata}", "Kayıt hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            EtiketleriListele();
            ModeliEgit(bilgiGoster: false);
            GoruntuyuIsle(sonGoruntu);
            DurumYaz($"Seçilen görüntüden '{etiket}' etiketine 1 örnek eklendi.");
        }

        // Kameradan gelen karelerden örnek toplar (her 3 karede bir, karede tek yüz varsa)
        private void OrnekKaydetAdimi(Mat goruntu, Rect[] yuzler)
        {
            kareSayaci++;
            if (kareSayaci % 3 != 0) return;   // birbirine çok benzeyen kareler olmasın diye

            if (yuzler.Length != 1)
            {
                DurumYaz($"Örnek kaydı: karede tek bir yüz olmalı (bulunan: {yuzler.Length}).");
                return;
            }

            string? hata = OrnegiKaydet(kayitEtiketi, goruntu, yuzler[0]);
            if (hata != null)
            {
                OrnekKaydiniBitir();
                DurumYaz($"Örnek kaydedilemedi: {hata}");
                return;
            }

            kaydedilecekOrnek--;
            prgOrnek.Value = OrnekSayisi - kaydedilecekOrnek;
            DurumYaz($"'{kayitEtiketi}' için örnek kaydediliyor: {prgOrnek.Value}/{OrnekSayisi}");

            if (kaydedilecekOrnek == 0)
            {
                OrnekKaydiniBitir();
                DurumYaz($"'{kayitEtiketi}' için {OrnekSayisi} örnek kaydedildi ve model yeniden eğitildi.");
            }
        }

        private string? OrnegiKaydet(string etiket, Mat goruntu, Rect bolge)
        {
            try
            {
                using Mat yuz = YuzAlgilayici.YuzuHazirla(goruntu, bolge);
                depo.Kaydet(etiket, yuz);
                return null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is OpenCVException)
            {
                return ex.Message;
            }
        }

        private void OrnekKaydiniBitir()
        {
            kaydedilecekOrnek = 0;
            btnOrnekKaydet.Enabled = algilayici != null;
            EtiketleriListele();
            ModeliEgit(bilgiGoster: false);
        }

        private void ModeliEgit(bool bilgiGoster)
        {
            try
            {
                int ornekSayisi = tanima.Egit(depo);
                if (ornekSayisi == 0)
                    lblModelDurum.Text = "Model eğitilmedi: kayıtlı örnek yok.";
                else
                    lblModelDurum.Text = $"Model: {tanima.EtiketSayisi} etiket, {ornekSayisi} örnek ile eğitildi." +
                                         (tanima.EtiketSayisi < 2 ? " (en az 2 etiket önerilir)" : "");

                if (bilgiGoster)
                    MessageBox.Show(ornekSayisi == 0
                                        ? "Eğitim için kayıtlı örnek yok. Önce bir etiket yazıp örnek kaydedin."
                                        : lblModelDurum.Text,
                                    "Model eğitimi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is OpenCVException)
            {
                lblModelDurum.Text = "Model eğitilemedi.";
                if (bilgiGoster)
                    MessageBox.Show($"Model eğitilemedi.\n\nAyrıntı: {ex.Message}", "Eğitim hatası",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                else
                    DurumYaz($"Model eğitilemedi: {ex.Message}");
            }
        }

        private void EtiketleriListele()
        {
            lstEtiketler.Items.Clear();
            etiketListesi.Clear();
            try
            {
                foreach (var (etiket, sayi) in depo.EtiketSayilari())
                {
                    etiketListesi.Add(etiket);
                    lstEtiketler.Items.Add($"{etiket}  ({sayi} örnek)");
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                DurumYaz($"Örnek klasörü okunamadı: {ex.Message}");
            }
            btnEtiketSil.Enabled = false;
        }

        private void BtnEtiketSil_Click(object? sender, EventArgs e)
        {
            int i = lstEtiketler.SelectedIndex;
            if (i < 0 || i >= etiketListesi.Count) return;

            string etiket = etiketListesi[i];
            if (MessageBox.Show($"'{etiket}' etiketinin tüm örnekleri silinsin mi?", "Etiketi sil",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                depo.EtiketiSil(etiket);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show($"Etiket silinemedi.\n\nAyrıntı: {ex.Message}", "Silme hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            EtiketleriListele();
            ModeliEgit(bilgiGoster: false);
            DurumYaz($"'{etiket}' etiketi silindi.");
        }

        private void BtnKlasorAc_Click(object? sender, EventArgs e)
        {
            Directory.CreateDirectory(depo.KlasorYolu);
            System.Diagnostics.Process.Start("explorer.exe", depo.KlasorYolu);
        }

        // ---------- Durum ----------

        private void KaynakDurumunuGuncelle()
        {
            if (kamera.Acik)
            {
                lblKaynakDurum.Text = "● KAMERA AÇIK";
                lblKaynakDurum.BackColor = Color.SeaGreen;
                btnKamera.Text = "■ Kamerayı Durdur";
            }
            else
            {
                btnKamera.Text = "▶ Kamerayı Başlat";
                lblKaynakDurum.Text = resimModu ? "RESİM GÖSTERİLİYOR" : "○ KAYNAK YOK";
                lblKaynakDurum.BackColor = resimModu ? Color.SteelBlue : Color.Gray;
            }
        }

        private void DurumYaz(string mesaj)
        {
            lblDurum.Text = mesaj;
        }
    }
}