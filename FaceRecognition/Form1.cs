using OpenCvSharp.Extensions;
using Cv2 = OpenCvSharp.Cv2;
using FlipMode = OpenCvSharp.FlipMode;
using ImreadModes = OpenCvSharp.ImreadModes;
using Mat = OpenCvSharp.Mat;
using OpenCVException = OpenCvSharp.OpenCVException;
using Rect = OpenCvSharp.Rect;

namespace FaceRecognition
{
    public partial class Form1 : Form
    {
        private readonly Kamera kamera = new Kamera();
        private YuzAlgilayici? algilayici;
        private readonly System.Windows.Forms.Timer kareZamanlayici = new System.Windows.Forms.Timer();

        private readonly PictureBox resim = new PictureBox();
        private readonly Button btnKamera = new Button();
        private readonly Button btnGorselSec = new Button();
        private readonly Label lblKaynakDurum = new Label();
        private readonly Label lblSonuc = new Label();
        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblDurum = new ToolStripStatusLabel();

        private Mat? sonGoruntu;      // ekranda gösterilen son görüntü
        private bool resimModu;       // dosyadan seçilmiş bir resim mi gösteriliyor
        private int bosKareSayisi;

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
                algilayici?.Dispose();
                sonGoruntu?.Dispose();
            };

            Shown += (s, e) => ModeliYukle();
        }

        private void ArayuzuOlustur()
        {
            Text = "Yüz Algılama ve Tanıma - YMH219";
            ClientSize = new System.Drawing.Size(1100, 700);
            MinimumSize = new System.Drawing.Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            resim.Dock = DockStyle.Fill;
            resim.SizeMode = PictureBoxSizeMode.Zoom;
            resim.BackColor = Color.FromArgb(30, 30, 30);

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

            lblSonuc.AutoSize = false;
            lblSonuc.Size = new System.Drawing.Size(265, 80);
            lblSonuc.TextAlign = ContentAlignment.MiddleCenter;
            lblSonuc.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblSonuc.BorderStyle = BorderStyle.FixedSingle;
            lblSonuc.BackColor = Color.White;
            lblSonuc.Text = "-";

            FlowLayoutPanel sag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 310,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(6)
            };
            sag.Controls.Add(Grup("Kaynak", 125, Satir(btnKamera, btnGorselSec), lblKaynakDurum));
            sag.Controls.Add(Grup("Sonuç", 135, lblSonuc));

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
            GroupBox grp = new GroupBox { Text = baslik, Width = 290, Height = yukseklik, Padding = new Padding(8) };
            grp.Controls.Add(ic);
            return grp;
        }

        private static FlowLayoutPanel Satir(params Control[] kontroller)
        {
            FlowLayoutPanel satir = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            satir.Controls.AddRange(kontroller);
            return satir;
        }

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

        private void GoruntuyuIsle(Mat goruntu)
        {
            if (!ReferenceEquals(sonGoruntu, goruntu))
                sonGoruntu?.Dispose();
            sonGoruntu = goruntu;

            Rect[] yuzler = algilayici?.YuzleriBul(goruntu) ?? Array.Empty<Rect>();
            GoruntuyuGoster(goruntu, yuzler);
            lblSonuc.Text = yuzler.Length == 0 ? "Yüz bulunamadı" : $"{yuzler.Length} yüz algılandı";
        }

        // Görüntüyü Bitmap'e çevirip yüzlerin etrafına dikdörtgen çizer
        private void GoruntuyuGoster(Mat goruntu, Rect[] yuzler)
        {
            Bitmap bmp = BitmapConverter.ToBitmap(goruntu);
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font yazi = new Font("Segoe UI", Math.Max(12, bmp.Width / 50f), FontStyle.Bold))
            using (Pen kalem = new Pen(Color.Gold, Math.Max(2, bmp.Width / 300f)))
            {
                foreach (Rect yuz in yuzler)
                {
                    g.DrawRectangle(kalem, yuz.X, yuz.Y, yuz.Width, yuz.Height);
                    SizeF olcu = g.MeasureString("Yüz", yazi);
                    float y = Math.Max(0, yuz.Y - olcu.Height);
                    g.FillRectangle(Brushes.Gold, yuz.X, y, olcu.Width, olcu.Height);
                    g.DrawString("Yüz", yazi, Brushes.Black, yuz.X, y);
                }
            }

            Image? eski = resim.Image;
            resim.Image = bmp;
            eski?.Dispose();
        }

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