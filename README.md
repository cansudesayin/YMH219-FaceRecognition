# YMH219 - Konuşma Uygulaması (Speech App)

Windows Forms ile geliştirilmiş, **metinden sese (Text-to-Speech)** ve **sesten metne (Speech-to-Text)** özelliklerini tek pencerede sunan bir uygulama. Yazılan metin seçilen sesle ve hızla sesli okunur; mikrofondan gelen konuşma metne dönüştürülüp zaman ve güven bilgisiyle listelenir. Konuşma işlemleri arka planda çalışır, arayüz donmaz.

Bu proje **Nesne Tabanlı Programlama (YMH 219)** dersi ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler

- **Dil:** C#
- **Platform:** .NET 10 (Windows Forms)
- **Geliştirme ortamı:** Visual Studio Community 2026
- **Konuşma sentezi (TTS):** `System.Speech.Synthesis.SpeechSynthesizer`
- **Konuşma tanıma (STT):** `System.Speech.Recognition.SpeechRecognitionEngine` + `DictationGrammar`
- **Dosya kaydı:** `StreamWriter` (UTF-8)
- **NuGet paketleri:** `System.Speech` (11.0.0)

## Kurulum ve Çalıştırma

**Gereksinimler:** Windows, Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü ile) ya da .NET 10 SDK. Metin okuma için hoparlör/kulaklık, konuşma tanıma için mikrofon gerekir.

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/cansudesayin/YMH219-SpeechApp.git
   ```
2. `YMH219-SpeechApp.slnx` dosyasını Visual Studio ile açın (NuGet paketi otomatik geri yüklenir) ve **F5** ile çalıştırın.

Komut satırından:

```bash
cd YMH219-SpeechApp
dotnet run --project SpeechApp
```

**Konuşma tanıyıcı kurulumu:** Windows'un masaüstü konuşma tanıma motorunda **Türkçe dil desteği bulunmaz**. Sesten metne özelliği için desteklenen bir dilin konuşma paketi kurulmalıdır (ör. İngilizce - ABD):

- *Ayarlar → Zaman ve dil → Dil → Dil ekle → English (United States) → Konuşma tanıma*, veya
- Yönetici PowerShell'de:
  ```powershell
  Add-WindowsCapability -Online -Name "Language.Speech~~~en-US~0.0.1.0"
  ```

Mikrofon için *Ayarlar → Gizlilik → Mikrofon* bölümünde masaüstü uygulamalarına izin verilmiş olmalıdır.

## Temel Özellikler

**Metinden Sese (TTS)**
- Bilgisayarda kurulu seslerin listelenmesi ve seçilmesi; Türkçe ses (ör. *Microsoft Tolga*) varsa otomatik seçilir.
- Okuma hızı ayarı (-10 ile +10 arası).
- **Oku**, **Duraklat / Devam Et**, **Durdur** ve **Temizle** işlemleri.
- Renkli durum göstergesi: ○ HAZIR / ● OKUNUYOR / ⏸ DURAKLATILDI.
- Boş metin ve ses bulunamaması durumlarında kullanıcıya uyarı gösterilir.

**Sesten Metne (STT)**
- Kurulu konuşma tanıyıcıların listelenmesi; önce Türkçe, yoksa İngilizce (ABD) tanıyıcı otomatik seçilir. Seçilen dile göre bilgilendirme notu gösterilir.
- **Dinlemeyi Başlat / Durdur**: mikrofon sürekli dinlenir, tanınan her cümle **saat ve güven yüzdesiyle** listeye eklenir (düşük güvenli sonuçlar soluk gösterilir).
- Tanınan metinleri **okuma alanına aktarma** (TTS ile sesli okutma).
- Tanınan metinleri **.txt dosyasına kaydetme**.
- Renkli durum göstergesi: ○ HAZIR / ● DİNLENİYOR.

**Ortak**
- Alt durum çubuğunda **aktif işlem bilgisi** (metin okunuyor / mikrofon dinleniyor / ikisi birden / yok).
- Hata yönetimi: kurulu tanıyıcı yoksa STT bölümü devre dışı bırakılır ve açıklama gösterilir; mikrofon yoksa veya izin verilmemişse, dinleme beklenmedik şekilde biterse veya dosya kaydedilemezse uygulama kapanmadan anlaşılır mesaj gösterilir.

## Sınıf Tasarımı

| Sınıf | Görevi |
|---|---|
| `MetinOkuyucu` | `SpeechSynthesizer` sarmalayıcısı: ses listesi/seçimi, hız, oku/duraklat/devam/durdur; durumu `OkumaDurumu` enum (Hazir, Okuyor, Duraklatildi) ile tutar, `DurumDegisti` ve `HataOlustu` olaylarıyla arayüzü bilgilendirir |
| `KonusmaTanima` | `SpeechRecognitionEngine` sarmalayıcısı: kurulu tanıyıcılar, dikte dilbilgisi, varsayılan mikrofon, sürekli dinleme; `MetinTanindi(metin, güven)`, `DurumDegisti`, `HataOlustu` olayları |
| `Form1` | Arayüz: TTS ve STT bölümleri, durum göstergeleri, dosya kaydı ve aktif işlem bilgisi |

Konuşma kütüphanesinin olayları farklı bir iş parçacığından gelebildiği için form, arayüz güncellemelerini `BeginInvoke` ile arayüz iş parçacığına aktarır. Her iki sınıf da `IDisposable` uygular ve form kapanırken kaynakları serbest bırakır.

## Ekran Görüntüleri

**Ana pencere: Türkçe ses (Microsoft Tolga) ile okuma duraklatılmış, aktif işlem bilgisi; sağda STT bölümü**

![Metinden sese](ekran-goruntuleri/ekran1.png)

**Hazır durumda uygulama ve konuşma tanıyıcı kurulu olmayan bilgisayarda hata yönetimi: STT bölümü devre dışı, açıklama mesajı gösteriliyor**

![Tanıyıcı bulunamadı](ekran-goruntuleri/ekran2.png)

## Bilinen Sınırlamalar ve Geliştirme Notları

- Windows masaüstü konuşma tanıma motoru **Türkçeyi desteklemez**; sesten metne yalnızca kurulu dillerde (ör. İngilizce) çalışır. Geliştirme yapılan bilgisayarda konuşma paketi indirilemediği için ekran görüntüsünde tanıyıcı bulunamadı durumu gösterilmiştir.
- `System.Speech` yalnızca Windows'ta çalışır.
- Dikte tanıma doğruluğu mikrofon kalitesine ve ortam gürültüsüne bağlıdır.
- Okuma ve dinleme aynı anda açıkken mikrofon hoparlör sesini algılayabilir; kulaklık kullanılması önerilir.
- İleride eklenebilecekler: Türkçe destekli bulut tabanlı tanıma servisi (ör. Azure Speech), okunan metni ses dosyasına (.wav) kaydetme, komut tanıma (belirli kelimelerle uygulamayı yönetme).

## Öğrenci Bilgileri

- **Ad Soyad:** Cansude Sayın
- **Öğrenci No:** 250541096
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
