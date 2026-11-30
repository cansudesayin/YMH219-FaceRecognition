# YMH219 - OpenCV ile Yüz Algılama ve Tanıma

Windows Forms ve **OpenCvSharp** ile geliştirilmiş bir yüz algılama ve tanıma uygulaması. Kameradan veya seçilen bir resimden alınan görüntüde yüzler **Haar Cascade** modeliyle bulunup dikdörtgenle işaretlenir. Kullanıcının uygulama içinde kaydettiği küçük yerel örnek kümesiyle **LBPH** algoritması eğitilir ve her yüz için tahmin edilen etiket ile güven skoru gösterilir.

Bu proje **Nesne Tabanlı Programlama (YMH 219)** dersi ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler

- **Dil:** C#
- **Platform:** .NET 10 (Windows Forms)
- **Geliştirme ortamı:** Visual Studio Community 2026
- **NuGet paketleri:**
  - `OpenCvSharp4.Windows` (OpenCV kütüphanesi ve Windows yerel bileşenleri)
  - `OpenCvSharp4.Extensions` (OpenCV `Mat` ↔ `System.Drawing.Bitmap` dönüşümü)
- **Yüz algılama:** `CascadeClassifier` + `haarcascade_frontalface_default.xml` (OpenCV'nin hazır modeli)
- **Yüz tanıma:** `LBPHFaceRecognizer` (Local Binary Patterns Histograms)
- **Kamera:** `VideoCapture` (DirectShow)

## Kurulum ve Çalıştırma

**Gereksinimler:** Windows, Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü ile) ya da .NET 10 SDK. Kamera özelliği için bir web kamerası gerekir; kamera yoksa **Görüntü Seç** ile resim dosyaları kullanılabilir.

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/cansudesayin/YMH219-FaceRecognition.git
   ```
2. `YMH219-FaceRecognition.slnx` dosyasını Visual Studio ile açın (NuGet paketleri otomatik geri yüklenir) ve **F5** ile çalıştırın.

Komut satırından:

```bash
cd YMH219-FaceRecognition
dotnet run --project FaceRecognition
```

`haarcascade_frontalface_default.xml` model dosyası depoda bulunur ve derleme sırasında çıktı klasörüne otomatik kopyalanır.

**Kullanım:**
1. **Kamerayı Başlat** (veya **Görüntü Seç...**). Yüzler sarı **"Yüz"** kutusuyla işaretlenir.
2. **Etiket** kutusuna bir ad yazın → **Örnek Kaydet (15 kare)**. Kameraya bakıp başınızı hafifçe çevirin. 15 örnek toplanınca model otomatik olarak yeniden eğitilir.
3. En az iki farklı etiket için örnek kaydedin. Kamera kapalıyken **Görüntü Seç** ile açılan bir resimdeki yüz de tek örnek olarak eklenebilir.
4. Tanınan yüzler yeşil kutu ve **"etiket (%güven)"** yazısıyla, eşiğin altında kalanlar kırmızı **"Bilinmiyor"** ile gösterilir.

## Temel Özellikler

- **Kamera Başlat / Durdur** ve **Görüntü Seç** (jpg, png, bmp). Büyük resimler algılama hızı için otomatik küçültülür.
- Görüntüdeki **tüm yüzlerin** dikdörtgenle işaretlenmesi (aynı karede birden fazla yüz).
- **Örnek ekleme ekranı:** etiket adı, kameradan otomatik 15 örnek toplama (ilerleme çubuğuyla), kayıtlı etiketler ve örnek sayıları listesi, etiket silme, örnek klasörünü açma.
- **Model eğitimi:** LBPH modeli kayıtlı örneklerle eğitilir. Uygulama açılışında ve her örnek kaydından sonra eğitim otomatik yapılır, **Modeli Eğit** ile elle de yapılabilir.
- **Tanıma sonucu:** tahmin edilen etiket ve **güven skoru**, hem görüntü üzerinde hem de sonuç panelinde gösterilir. Model durumu (etiket ve örnek sayısı) da görüntülenir.
- **Gizlilik:** "Yüzleri bulanıklaştır" seçeneği ekranda gösterilen yüz bölgelerini pikselleştirir. Tanıma, orijinal görüntü üzerinde çalışmaya devam eder.
- **Hata yönetimi:** model dosyası bulunamazsa veya bozuksa, kamera açılamazsa ya da bağlantısı koparsa, resim dosyası okunamazsa, örnek kaydedilemezse veya etiket geçersizse uygulama kapanmadan anlaşılır mesaj gösterilir.

## Sınıf Tasarımı

| Sınıf | Görevi |
|---|---|
| `Kamera` | `VideoCapture` sarmalayıcısı: kamerayı açma, kare okuma, kapatma; kamera yoksa açıklayıcı hata |
| `YuzAlgilayici` | Haar Cascade modelini yükler (dosya yoksa `FileNotFoundException`); yüz bölgelerini bulur; yüzü tanıma için gri, 100x100 ve histogramı dengelenmiş hale getirir |
| `OrnekDeposu` | Eğitim örneklerini etiket adlı klasörlerde PNG olarak saklar; etiket listesi, örnek yükleme ve silme |
| `YuzTanima` | LBPH modelini örneklerle eğitir; yüz için `Tahmin` (etiket, güven, tanındı mı) döndürür |
| `Tahmin` (record) | Tanıma sonucunu taşıyan veri tipi |
| `Form1` | Arayüz: görüntü alanı, kaynak / eğitim / sonuç panelleri, kare zamanlayıcısı, çizim ve durum bilgisi |

Kamera kareleri bir `Timer` ile yaklaşık 30 kare/sn okunur. Her karede yüzler algılanır, varsa tanıma yapılır ve sonuç `PictureBox` üzerinde gösterilir. Sınıflar `IDisposable` uygular ve form kapanırken kamera ile OpenCV kaynakları serbest bırakılır.

## Örnek Veri Kümesi

Föyde belirtilen "öğrenci kendi yüzünün farklı örneklerini kullanabilir" seçeneği uygulanmıştır. Tanıma, öğrencinin kendi yüzünden kamerayla toplanan iki etiketle gösterilmiştir:

| Etiket | Açıklama | Örnek sayısı |
|---|---|---|
| `cansude` | Gözlüklü | 30 |
| `cansude2` | Gözlüksüz | 30 |

Örnekler uygulama içinden kaydedilmiş olup yalnızca yerel bilgisayarda tutulur; depoya eklenmemiştir.

## Ekran Görüntüleri

**Kameradan yüz tanıma: etiket ve güven skoru, kayıtlı iki etiket ve model durumu**

![Yüz tanıma](ekran-goruntuleri/ekran1.png)

**"Yüzleri bulanıklaştır" seçeneği açık: yüz pikselleştirilmiş, ikinci etiket tanınıyor**

![Bulanıklaştırma](ekran-goruntuleri/ekran2.png)

## Bilinen Sınırlamalar ve Geliştirme Notları

- LBPH basit bir algoritmadır; az sayıda örnekle **güven skorları düşük** (%25–40 civarı) çıkabilir ve ışık, açı veya mesafe değiştiğinde yüz "Bilinmiyor" olarak görülebilir. Aynı kişinin benzer görünümleri (ör. gözlüklü/gözlüksüz) birbirine karışabilir. Ortam değişince aynı etikete yeni örnek eklemek sonucu iyileştirir.
- Haar Cascade yalnızca önden bakan yüzleri iyi algılar; yandan görünen yüzleri kaçırabilir, nadiren yüz olmayan bölgeleri de yüz sanabilir.
- Güven skoru, LBPH mesafesinden basit bir dönüşümle hesaplanır (`100 - mesafe`); olasılık değildir.
- Eğitim örnekleri `%APPDATA%\YMH219-FaceRecognition\ornekler` klasöründe yerel olarak tutulur ve depoya eklenmez.
- **Kapsam ve gizlilik:** Uygulama yalnızca ders kapsamında, kişinin kendi yüzü veya izin veren gönüllülerle yerel olarak kullanılmak üzere hazırlanmıştır. İzinsiz kimlik tespiti veya gizli görüntü toplama amacıyla kullanılmamalıdır.
- İleride eklenebilecekler: derin öğrenme tabanlı algılama (DNN), algılanan yüzleri ayrı klasöre kaydetme, eğitilmiş modeli dosyaya kaydedip yeniden yükleme, kamera seçimi.

## Öğrenci Bilgileri

- **Ad Soyad:** Cansude Sayın
- **Öğrenci No:** 250541096
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
