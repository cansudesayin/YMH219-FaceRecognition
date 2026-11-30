using OpenCvSharp;

namespace FaceRecognition
{
    // Bilgisayar kamerasını açar, kare okur ve kapatır
    public class Kamera : IDisposable
    {
        private VideoCapture? yakalayici;

        public bool Acik => yakalayici != null && yakalayici.IsOpened();

        public void Baslat(int kameraNo = 0)
        {
            Durdur();

            VideoCapture yeni = new VideoCapture(kameraNo, VideoCaptureAPIs.DSHOW);
            if (!yeni.IsOpened())
            {
                yeni.Dispose();
                throw new InvalidOperationException(
                    "Kamera açılamadı. Kameranın bağlı olduğundan, başka bir uygulama tarafından kullanılmadığından " +
                    "ve Windows Ayarlar > Gizlilik > Kamera bölümünde masaüstü uygulamalarına izin verildiğinden emin olun.");
            }
            yakalayici = yeni;
        }

        // Kameradan bir kare okur; okunamazsa null döner
        public Mat? KareAl()
        {
            if (yakalayici == null) return null;

            Mat kare = new Mat();
            if (!yakalayici.Read(kare) || kare.Empty())
            {
                kare.Dispose();
                return null;
            }
            return kare;
        }

        public void Durdur()
        {
            if (yakalayici == null) return;
            yakalayici.Release();
            yakalayici.Dispose();
            yakalayici = null;
        }

        public void Dispose()
        {
            Durdur();
        }
    }
}