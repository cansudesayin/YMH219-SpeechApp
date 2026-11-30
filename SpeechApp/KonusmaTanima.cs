using System.Speech.Recognition;

namespace SpeechApp
{
    // Speech-to-Text: mikrofondan gelen konuşmayı metne dönüştürür
    public class KonusmaTanima : IDisposable
    {
        // Hazır ifade modunda tanınabilecek cümleler (serbest dikteye göre çok daha isabetli)
        public static readonly string[] HazirIfadeler =
        {
            "hello", "good morning", "good evening", "thank you", "how are you",
            "my name is cans", "this is a test", "open the window", "read the text", "stop listening"
        };

        private SpeechRecognitionEngine? motor;

        public bool Dinliyor { get; private set; }

        public event Action<string, float>? MetinTanindi;   // tanınan metin, güven (0-1)
        public event Action? DurumDegisti;
        public event Action<string>? HataOlustu;

        // Bilgisayarda kurulu konuşma tanıyıcılar (ör. en-US, de-DE)
        public static List<RecognizerInfo> KuruluTanimayicilar()
        {
            return SpeechRecognitionEngine.InstalledRecognizers().ToList();
        }

        // serbestDikte = true: her şeyi tanımaya çalışır (DictationGrammar)
        // serbestDikte = false: yalnızca HazirIfadeler listesindeki cümleleri tanır (Choices + GrammarBuilder)
        public void Baslat(RecognizerInfo tanimayici, bool serbestDikte)
        {
            if (Dinliyor) return;
            MotoruKapat();

            SpeechRecognitionEngine yeniMotor = new SpeechRecognitionEngine(tanimayici);
            try
            {
                if (serbestDikte)
                {
                    yeniMotor.LoadGrammar(new DictationGrammar());
                }
                else
                {
                    GrammarBuilder kurucu = new GrammarBuilder(new Choices(HazirIfadeler)) { Culture = tanimayici.Culture };
                    yeniMotor.LoadGrammar(new Grammar(kurucu));
                }

                // Cümle sonunda biraz daha uzun sessizlik beklenir; cümle parçalara bölünmeden tanınır
                yeniMotor.EndSilenceTimeout = TimeSpan.FromSeconds(0.8);
                yeniMotor.EndSilenceTimeoutAmbiguous = TimeSpan.FromSeconds(1.2);

                yeniMotor.SetInputToDefaultAudioDevice();   // mikrofon yoksa hata fırlatır
            }
            catch
            {
                yeniMotor.Dispose();
                throw;
            }

            yeniMotor.SpeechRecognized += Motor_SpeechRecognized;
            yeniMotor.RecognizeCompleted += Motor_RecognizeCompleted;
            motor = yeniMotor;

            motor.RecognizeAsync(RecognizeMode.Multiple);   // durdurulana kadar sürekli dinler
            Dinliyor = true;
            DurumDegisti?.Invoke();
        }

        public void Durdur()
        {
            if (!Dinliyor) return;
            MotoruKapat();
            Dinliyor = false;
            DurumDegisti?.Invoke();
        }

        private void MotoruKapat()
        {
            if (motor == null) return;
            motor.SpeechRecognized -= Motor_SpeechRecognized;
            motor.RecognizeCompleted -= Motor_RecognizeCompleted;
            motor.RecognizeAsyncCancel();
            motor.Dispose();
            motor = null;
        }

        private void Motor_SpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(e.Result?.Text)) return;
            MetinTanindi?.Invoke(e.Result.Text, e.Result.Confidence);
        }

        // Dinleme beklenmedik şekilde biterse (ör. mikrofon çıkarıldı)
        private void Motor_RecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
        {
            if (e.Error != null)
                HataOlustu?.Invoke($"Dinleme durdu: {e.Error.Message}");

            Dinliyor = false;
            DurumDegisti?.Invoke();
        }

        public void Dispose()
        {
            MotoruKapat();
            Dinliyor = false;
        }
    }
}