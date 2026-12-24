using System.Runtime.InteropServices;
using UnityEngine;

namespace SatisfyRings.Core
{
    public enum HapticStrength
    {
        Light,
        Medium,
        Heavy,
        Success,
        Error
    }

    /// <summary>
    /// Cross-platform haptics service:
    /// - iOS: native UIImpactFeedbackGenerator / UINotificationFeedbackGenerator via HapticsBridge.mm
    /// - Android: VibrationEffect via AndroidJavaObject
    /// - Editor/Desktop: safe no-op
    /// </summary>
    public static class HapticService
    {
        public static bool Enabled { get; set; } = true;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _SR_TriggerImpact(int style);

        [DllImport("__Internal")]
        private static extern void _SR_TriggerNotification(int type);
#endif

        public static void Trigger(HapticStrength strength)
        {
            if (!Enabled) return;

#if UNITY_IOS && !UNITY_EDITOR
            switch (strength)
            {
                case HapticStrength.Light:
                    _SR_TriggerImpact(0);
                    break;
                case HapticStrength.Medium:
                    _SR_TriggerImpact(1);
                    break;
                case HapticStrength.Heavy:
                    _SR_TriggerImpact(2);
                    break;
                case HapticStrength.Success:
                    _SR_TriggerNotification(0);
                    break;
                case HapticStrength.Error:
                    _SR_TriggerNotification(2);
                    break;
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            TriggerAndroid(strength);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void TriggerAndroid(HapticStrength strength)
        {
            long ms = strength switch
            {
                HapticStrength.Light => 10,
                HapticStrength.Medium => 22,
                HapticStrength.Heavy => 40,
                HapticStrength.Success => 35,
                HapticStrength.Error => 60,
                _ => 15
            };

            int amplitude = strength switch
            {
                HapticStrength.Light => 80,
                HapticStrength.Medium => 150,
                HapticStrength.Heavy => 240,
                HapticStrength.Success => 210,
                HapticStrength.Error => 255,
                _ => 120
            };

            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null) return;

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                int sdkInt = version.GetStatic<int>("SDK_INT");
                if (sdkInt >= 26)
                {
                    using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    // Also makes Unity add the VIBRATE permission, which the calls above need.
                    Handheld.Vibrate();
                }
            }
            catch
            {
                // Ignore if device lacks vibrator hardware
            }
        }
#endif
    }
}
