using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition
{
    // Tanıma sonucu: tahmin edilen etiket, güven yüzdesi ve eşiğe göre tanınıp tanınmadığı
    public record Tahmin(string Etiket, double Guven, bool Taninan);

    // LBPH (Local Binary Patterns Histograms) algoritması ile yüz tanıma
    public class YuzTanima : IDisposable
    {
        // LBPH mesafesi bu değerden büyükse yüz "Bilinmiyor" sayılır (küçük mesafe = daha benzer)
        private const double TanimaEsigi = 80;

        private LBPHFaceRecognizer? model;
        private readonly List<string> etiketler = new List<string>();

        public bool Egitildi => model != null;
        public int EtiketSayisi => etiketler.Count;

        // Kayıtlı tüm örneklerle modeli baştan eğitir; kullanılan örnek sayısını döndürür
        public int Egit(OrnekDeposu depo)
        {
            List<(string Etiket, Mat Yuz)> ornekler = depo.TumOrnekleriYukle();
            try
            {
                model?.Dispose();
                model = null;
                etiketler.Clear();

                if (ornekler.Count == 0)
                    return 0;

                // Her etikete bir numara verilir (model numaralarla çalışır)
                etiketler.AddRange(ornekler.Select(o => o.Etiket).Distinct().OrderBy(e => e));
                int[] numaralar = ornekler.Select(o => etiketler.IndexOf(o.Etiket)).ToArray();

                LBPHFaceRecognizer yeniModel = LBPHFaceRecognizer.Create();
                yeniModel.Train(ornekler.Select(o => o.Yuz), numaralar);
                model = yeniModel;
                return ornekler.Count;
            }
            finally
            {
                foreach (var ornek in ornekler)
                    ornek.Yuz.Dispose();
            }
        }

        // Hazırlanmış (gri, 100x100) yüz görüntüsünün kime ait olduğunu tahmin eder
        public Tahmin? Tani(Mat griYuz)
        {
            if (model == null) return null;

            model.Predict(griYuz, out int numara, out double mesafe);
            if (numara < 0 || numara >= etiketler.Count)
                return new Tahmin("Bilinmiyor", 0, false);

            double guven = Math.Clamp(100 - mesafe, 0, 100);
            return new Tahmin(etiketler[numara], guven, mesafe <= TanimaEsigi);
        }

        public void Dispose()
        {
            model?.Dispose();
            model = null;
        }
    }
}