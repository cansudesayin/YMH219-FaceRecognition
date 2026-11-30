using OpenCvSharp;

namespace FaceRecognition
{
    // Eğitim örneklerini (gri, 100x100 yüz görüntüleri) etiket adlı klasörlerde saklar.
    // Örnekler proje klasöründe değil, kullanıcının AppData klasöründe tutulur (GitHub'a gitmez).
    public class OrnekDeposu
    {
        public string KlasorYolu { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "YMH219-FaceRecognition", "ornekler");

        // Etiket klasör adı olarak kullanılacağı için geçersiz dosya adı karakterleri içermemeli
        public static bool GecerliEtiket(string etiket)
        {
            return etiket.Length > 0 && etiket.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        public void Kaydet(string etiket, Mat yuz)
        {
            string klasor = Path.Combine(KlasorYolu, etiket);
            Directory.CreateDirectory(klasor);

            Cv2.ImEncode(".png", yuz, out byte[] veri);
            File.WriteAllBytes(Path.Combine(klasor, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}.png"), veri);
        }

        // Her etiket ve o etikete ait örnek sayısı
        public List<(string Etiket, int Sayi)> EtiketSayilari()
        {
            if (!Directory.Exists(KlasorYolu))
                return new List<(string, int)>();

            return Directory.GetDirectories(KlasorYolu)
                            .Select(k => (Etiket: Path.GetFileName(k), Sayi: Directory.GetFiles(k, "*.png").Length))
                            .Where(x => x.Sayi > 0)
                            .OrderBy(x => x.Etiket)
                            .ToList();
        }

        // Tüm örnekleri etiketleriyle birlikte gri görüntü olarak yükler
        public List<(string Etiket, Mat Yuz)> TumOrnekleriYukle()
        {
            List<(string Etiket, Mat Yuz)> ornekler = new List<(string, Mat)>();
            if (!Directory.Exists(KlasorYolu))
                return ornekler;

            foreach (string klasor in Directory.GetDirectories(KlasorYolu))
            {
                string etiket = Path.GetFileName(klasor);
                foreach (string dosya in Directory.GetFiles(klasor, "*.png"))
                {
                    Mat yuz = Cv2.ImDecode(File.ReadAllBytes(dosya), ImreadModes.Grayscale);
                    if (yuz.Empty() || yuz.Width != YuzAlgilayici.YuzBoyutu.Width || yuz.Height != YuzAlgilayici.YuzBoyutu.Height)
                    {
                        yuz.Dispose();     // bozuk veya farklı boyutlu dosyalar atlanır
                        continue;
                    }
                    ornekler.Add((etiket, yuz));
                }
            }
            return ornekler;
        }

        public void EtiketiSil(string etiket)
        {
            string klasor = Path.Combine(KlasorYolu, etiket);
            if (Directory.Exists(klasor))
                Directory.Delete(klasor, true);
        }
    }
}