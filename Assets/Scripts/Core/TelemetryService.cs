using System;
using System.Collections.Generic;
using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Production-ready telemetry & crash reporting facade.
    /// Keeps a bounded ring-buffer of recent errors/events locally and provides
    /// clean integration points for Firebase Crashlytics / Sentry / GameAnalytics.
    /// </summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TelemetryService
    {
        public const string PrivacyPolicyUrl = "https://github.com/Winststreloc/CatBalls/blob/main/docs/PRIVACY_POLICY.md";

        private static readonly Queue<string> RecentLogs = new();
        private const int MaxLogEntries = 50;
        private static bool _hooked;

        public static void Initialize()
        {
            if (_hooked) return;
            _hooked = true;
            Application.logMessageReceived += HandleUnityLog;
            TrackEvent("session_start", $"platform={Application.platform},ver={Application.version}");
        }

        public static void Shutdown()
        {
            if (!_hooked) return;
            _hooked = false;
            Application.logMessageReceived -= HandleUnityLog;
        }

        private static void HandleUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
            {
                Record($"[{type}] {condition}");
                // TODO: forward to Crashlytics / Sentry SDK when added to the project.
            }
        }

        public static void TrackEvent(string eventName, string metadata = "")
        {
            Record($"[EVT] {eventName} {metadata}".Trim());
            // TODO: forward to Firebase Analytics / GameAnalytics SDK when added.
        }

        public static void LogException(string context, Exception ex)
        {
            Record($"[EX] {context}: {ex.Message}");
            Debug.LogWarning($"[Telemetry] {context}: {ex}");
        }

        private static void Record(string line)
        {
            if (RecentLogs.Count >= MaxLogEntries)
                RecentLogs.Dequeue();
            RecentLogs.Enqueue($"{DateTime.UtcNow:HH:mm:ss} {line}");
        }

        public static void OpenPrivacyPolicy()
        {
            Application.OpenURL(PrivacyPolicyUrl);
        }
    }
}
