using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Pawtchwork
{
    // Light taptic feedback: UIImpactFeedbackGenerator on iOS (Plugins/iOS/PawHaptics.mm), VibrationEffect on Android.
    public static class Haptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void _PawHaptic(int style);
#endif

        public static void Light() => Fire(0);
        public static void Medium() => Fire(1);
        public static void Heavy() => Fire(2);
        public static void Success() => Fire(3);
        public static void Purr() => Fire(4);         // a very soft tick, fired on every beat while a cat is petted

        static void Fire(int style)
        {
            if (!SaveData.Haptics) return;
#if UNITY_IOS && !UNITY_EDITOR
            _PawHaptic(style);
#elif UNITY_ANDROID && !UNITY_EDITOR
            switch (style)
            {
                case 0: AndroidVibrate(12, 70); break;
                case 1: AndroidVibrate(20, 140); break;
                case 2: AndroidVibrate(35, 255); break;
                case 4: AndroidVibrate(6, 45); break;
                default: AndroidVibrate(28, 180); break;
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static int _sdk = -1;

        static void AndroidVibrate(long ms, int amplitude)
        {
            try
            {
                if (_vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    {
                        var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                    using (var ver = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = ver.GetStatic<int>("SDK_INT");
                }
                if (_vibrator == null) return;
                if (_sdk >= 26)
                {
                    using (var fx = new AndroidJavaClass("android.os.VibrationEffect"))
                    {
                        var effect = fx.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else _vibrator.Call("vibrate", ms);
            }
            catch (System.Exception) { }
        }
#endif

        // Never called at runtime; referencing it makes Unity add the Android VIBRATE permission.
#if UNITY_ANDROID || UNITY_IOS
        public static void RequestVibratePermission() { Handheld.Vibrate(); }
#endif
    }
}
