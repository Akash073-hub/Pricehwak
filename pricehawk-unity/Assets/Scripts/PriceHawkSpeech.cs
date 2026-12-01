using UnityEngine;

namespace PriceHawk
{
    /// <summary>
    /// Lightweight native Android Text-to-Speech helper using Unity's AndroidJNI.
    /// Speaks scanned product names and Amazon/Flipkart prices aloud on Android devices.
    /// </summary>
    public static class PriceHawkSpeech
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject tts;
        static bool initialized;
        static string pendingUtterance;

        class TtsInitListener : AndroidJavaProxy
        {
            public TtsInitListener() : base("android.speech.tts.TextToSpeech$OnInitListener") { }

            public void onInit(int status)
            {
                if (status == 0) // TextToSpeech.SUCCESS
                {
                    initialized = true;
                    try
                    {
                        using (var locale = new AndroidJavaObject("java.util.Locale", "en", "IN"))
                        {
                            tts?.Call<int>("setLanguage", locale);
                        }
                    }
                    catch { }

                    if (!string.IsNullOrEmpty(pendingUtterance))
                    {
                        string msg = pendingUtterance;
                        pendingUtterance = null;
                        SpeakInternal(msg);
                    }
                }
            }
        }
#endif

        public static void SpeakPrice(BarcodeScanResult res)
        {
            if (res == null || string.IsNullOrEmpty(res.name)) return;

            int amz = res.amazonPrice > 0 ? res.amazonPrice : res.currentPrice;
            int flp = res.flipkartPrice > 0 ? res.flipkartPrice : res.currentPrice;
            int best = Mathf.Min(amz, flp);
            string bestStore = amz <= flp ? "Amazon" : "Flipkart";

            string text = res.name + ". Best price " + best + " rupees on " + bestStore + ".";
            if (amz != flp && amz > 0 && flp > 0)
            {
                string otherStore = bestStore == "Amazon" ? "Flipkart" : "Amazon";
                int otherPrice = bestStore == "Amazon" ? flp : amz;
                text += " " + otherStore + " is " + otherPrice + " rupees.";
            }

            Speak(text);
        }

        public static void Speak(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            Debug.Log("[PriceHawk Voice] " + message);

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        if (tts == null)
                        {
                            pendingUtterance = message;
                            tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new TtsInitListener());
                        }
                        else if (!initialized)
                        {
                            pendingUtterance = message;
                        }
                        else
                        {
                            SpeakInternal(message);
                        }
                    }));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[PriceHawk Voice] Android TTS unavailable: " + e.Message);
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void SpeakInternal(string message)
        {
            if (tts == null) return;
            try
            {
                // QUEUE_FLUSH = 0
                tts.Call<int>("speak", message, 0, null, "pricehawk-tts");
            }
            catch
            {
                try { tts.Call<int>("speak", message, 0, null); } catch { }
            }
        }
#endif

        public static void Shutdown()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (tts != null)
            {
                try
                {
                    tts.Call<int>("stop");
                    tts.Call("shutdown");
                    tts.Dispose();
                }
                catch { }
                tts = null;
                initialized = false;
                pendingUtterance = null;
            }
#endif
        }
    }
}
