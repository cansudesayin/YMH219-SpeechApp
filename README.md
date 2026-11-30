# YMH219 - Konuşma Uygulaması (Speech App)

Windows Forms ile geliştirilmiş, **metinden sese (Text-to-Speech)** ve **sesten metne (Speech-to-Text)** özelliklerini tek pencerede sunan bir uygulama. Yazılan metin seçilen sesle ve hızla sesli okunur; mikrofondan gelen konuşma metne dönüştürülüp zaman ve güven bilgisiyle listelenir. Konuşma işlemleri arka planda çalışır, arayüz donmaz.

Bu proje **Nesne Tabanlı Programlama (YMH 219)** dersi ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler

- **Dil:** C#
- **Platform:** .NET 10 (Windows Forms)
- **Geliştirme ortamı:** Visual Studio Community 2026
- **Konuşma sentezi (TTS):** `System.Speech.Synthesis.SpeechSynthesizer`
- **Konuşma tanıma (STT):** `System.Speech.Recognition.SpeechRecognitionEngine` + `DictationGrammar` (serbest dikte) ve `GrammarBuilder` / `Choices` (hazır ifade modu)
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
- İki tanıma modu:
  - **Hazır ifade modu** (varsayılan): yalnızca tanımlı ifadeler (*hello, good morning, good evening, thank you, how are you, my name is cans, this is a test, open the window, read the text, stop listening*) tanınır. Dilbilgisi küçük olduğu için çok daha isabetlidir. İfade listesi arayüzde gösterilir.
  - **Serbest dikte**: her türlü konuşma metne çevrilmeye çalışılır (`DictationGrammar`).
- **Dinlemeyi Başlat / Durdur**: mikrofon sürekli dinlenir, tanınan her cümle **saat ve güven yüzdesiyle** listeye eklenir (düşük güvenli sonuçlar soluk gösterilir). Cümle sonu için bekleme süreleri (`EndSilenceTimeout`) cümlelerin bölünmeden tanınacağı şekilde ayarlanmıştır.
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
| `KonusmaTanima` | `SpeechRecognitionEngine` sarmalayıcısı: kurulu tanıyıcılar, serbest dikte veya hazır ifade dilbilgisi, varsayılan mikrofon, sürekli dinleme; `MetinTanindi(metin, güven)`, `DurumDegisti`, `HataOlustu` olayları |
| `Form1` | Arayüz: TTS ve STT bölümleri, durum göstergeleri, dosya kaydı ve aktif işlem bilgisi |

Konuşma kütüphanesinin olayları farklı bir iş parçacığından gelebildiği için form, arayüz güncellemelerini `BeginInvoke` ile arayüz iş parçacığına aktarır. Her iki sınıf da `IDisposable` uygular ve form kapanırken kaynakları serbest bırakır.

## Ekran Görüntüleri

**Metinden sese: Türkçe ses (Microsoft Tolga) ile okuma duraklatılmış ve aktif işlem bilgisi. Sağda, konuşma tanıyıcı henüz kurulu değilken STT bölümünün devre dışı bırakılıp uyarı gösterilmesi (hata yönetimi)**

![Metinden sese](ekran-goruntuleri/ekran1.png)

**Sesten metne: İngilizce (en-US) tanıyıcı ve hazır ifade modu ile tanınan cümle, saat ve güven skoru**

![Sesten metne](ekran-goruntuleri/ekran2.png)

## Bilinen Sınırlamalar ve Geliştirme Notları

- Windows masaüstü konuşma tanıma motoru **Türkçeyi desteklemez**; sesten metne yalnızca kurulu dillerde (ör. İngilizce) çalışır. Varsayılan olarak tanıyıcı kurulu gelmeyebilir; kurulum adımları yukarıda verilmiştir.
- **Serbest dikte doğruluğu düşüktür**: eski masaüstü motoru kullanıcının sesine göre eğitilmemişse, aksan, zayıf dizüstü mikrofonu veya ortam gürültüsü nedeniyle yanlış sonuç verebilir. Geliştirme yapılan bilgisayarda mikrofon seviyesi düşük olduğu için güvenilir sonuçlar hazır ifade modunda alınmıştır.
- `System.Speech` yalnızca Windows'ta çalışır.
- Okuma ve dinleme aynı anda açıkken mikrofon hoparlör sesini algılayabilir; kulaklık kullanılması önerilir.
- İleride eklenebilecekler: Türkçe destekleyen ve daha isabetli bir tanıma motoru (ör. çevrimdışı Whisper modeli veya Azure Speech), okunan metni ses dosyasına (.wav) kaydetme, komut tanıma (belirli kelimelerle uygulamayı yönetme).

## Öğrenci Bilgileri

- **Ad Soyad:** Cansude Sayın
- **Öğrenci No:** 250541096
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
