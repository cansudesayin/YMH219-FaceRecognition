using OpenCvSharp;

namespace FaceRecognition
{
    // Haar Cascade modeli ile görüntüdeki yüzlerin konumlarını bulur
    public class YuzAlgilayici : IDisposable
    {
        public const string ModelDosyasi = "haarcascade_frontalface_default.xml";

        // Tanıma için tüm yüz örnekleri bu boyuta getirilir
        public static readonly OpenCvSharp.Size YuzBoyutu = new OpenCvSharp.Size(100, 100);

        private readonly CascadeClassifier siniflandirici;

        public YuzAlgilayici()
        {
            string yol = Path.Combine(AppContext.BaseDirectory, ModelDosyasi);
            if (!File.Exists(yol))
                throw new FileNotFoundException($"Yüz algılama model dosyası bulunamadı: {ModelDosyasi}", yol);

            siniflandirici = new CascadeClassifier(yol);
            if (siniflandirici.Empty())
                throw new InvalidDataException("Yüz algılama model dosyası okunamadı veya bozuk.");
        }

        // Görüntüdeki tüm yüzlerin dikdörtgen bölgelerini döndürür
        public Rect[] YuzleriBul(Mat goruntu)
        {
            using Mat gri = GriyeCevir(goruntu);
            Cv2.EqualizeHist(gri, gri);   // ışık farklarını dengeler
            return siniflandirici.DetectMultiScale(gri, 1.1, 5, HaarDetectionTypes.ScaleImage,
                                                   new OpenCvSharp.Size(80, 80));
        }

        // Yüz bölgesini keser; gri, sabit boyutlu ve kontrastı dengelenmiş hale getirir
        public static Mat YuzuHazirla(Mat goruntu, Rect bolge)
        {
            Rect sinirli = bolge.Intersect(new Rect(0, 0, goruntu.Width, goruntu.Height));
            using Mat kesit = new Mat(goruntu, sinirli);
            using Mat gri = GriyeCevir(kesit);

            Mat sonuc = new Mat();
            Cv2.Resize(gri, sonuc, YuzBoyutu);
            Cv2.EqualizeHist(sonuc, sonuc);
            return sonuc;
        }

        private static Mat GriyeCevir(Mat goruntu)
        {
            Mat gri = new Mat();
            if (goruntu.Channels() == 1)
                goruntu.CopyTo(gri);
            else
                Cv2.CvtColor(goruntu, gri, ColorConversionCodes.BGR2GRAY);
            return gri;
        }

        public void Dispose()
        {
            siniflandirici.Dispose();
        }
    }
}