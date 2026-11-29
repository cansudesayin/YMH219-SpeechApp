using System.Speech.Synthesis;

namespace SpeechApp
{
    public enum OkumaDurumu
    {
        Hazir,
        Okuyor,
        Duraklatildi
    }

    // Text-to-Speech: metni sesli okur; okuma, duraklatma, devam ve durdurma işlemlerini yönetir
    public class MetinOkuyucu : IDisposable
    {
        private readonly SpeechSynthesizer sentezleyici = new SpeechSynthesizer();
        private Prompt? aktifIstek;

        public OkumaDurumu Durum { get; private set; } = OkumaDurumu.Hazir;

        public event Action? DurumDegisti;
        public event Action<string>? HataOlustu;

        public MetinOkuyucu()
        {
            sentezleyici.SetOutputToDefaultAudioDevice();
            sentezleyici.SpeakCompleted += Sentezleyici_SpeakCompleted;
        }

        // Bilgisayarda kurulu ve etkin sesler (ör. "Microsoft Tolga Desktop")
        public List<string> KuruluSesler()
        {
            return sentezleyici.GetInstalledVoices()
                               .Where(s => s.Enabled)
                               .Select(s => s.VoiceInfo.Name)
                               .ToList();
        }

        public void SesSec(string sesAdi)
        {
            sentezleyici.SelectVoice(sesAdi);
        }

        // Okuma hızı: -10 (en yavaş) ile 10 (en hızlı) arası
        public int Hiz
        {
            get => sentezleyici.Rate;
            set => sentezleyici.Rate = Math.Clamp(value, -10, 10);
        }

        public void Oku(string metin)
        {
            if (Durum != OkumaDurumu.Hazir)
                Durdur();

            aktifIstek = sentezleyici.SpeakAsync(metin);   // arka planda okur, arayüz donmaz
            Durum = OkumaDurumu.Okuyor;
            DurumDegisti?.Invoke();
        }

        public void DuraklatDevamEt()
        {
            if (Durum == OkumaDurumu.Okuyor)
            {
                sentezleyici.Pause();
                Durum = OkumaDurumu.Duraklatildi;
            }
            else if (Durum == OkumaDurumu.Duraklatildi)
            {
                sentezleyici.Resume();
                Durum = OkumaDurumu.Okuyor;
            }
            DurumDegisti?.Invoke();
        }

        public void Durdur()
        {
            if (Durum == OkumaDurumu.Hazir) return;

            // Duraklatılmış okuma önce devam ettirilmeli, yoksa iptal işlemi tamamlanmaz
            if (Durum == OkumaDurumu.Duraklatildi)
                sentezleyici.Resume();

            sentezleyici.SpeakAsyncCancelAll();
            aktifIstek = null;
            Durum = OkumaDurumu.Hazir;
            DurumDegisti?.Invoke();
        }

        // Okuma bittiğinde (veya hata oluştuğunda) çağrılır
        private void Sentezleyici_SpeakCompleted(object? sender, SpeakCompletedEventArgs e)
        {
            if (e.Prompt != aktifIstek) return;       // iptal edilmiş eski okumanın bildirimi

            if (e.Error != null)
                HataOlustu?.Invoke($"Metin okunamadı: {e.Error.Message}");

            aktifIstek = null;
            Durum = OkumaDurumu.Hazir;
            DurumDegisti?.Invoke();
        }

        public void Dispose()
        {
            Durdur();
            sentezleyici.Dispose();
        }
    }
}