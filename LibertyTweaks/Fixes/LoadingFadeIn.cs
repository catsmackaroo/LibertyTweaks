using IVSDKDotNet;
using System;
using static IVSDKDotNet.Native.Natives;

// Credits: catsmackaroo

namespace LibertyTweaks
{
    internal class LoadingFadeIn
    {
        private static bool _enable;
        private static bool _firstFrame = true;
        private static uint _duration = 12000;
        private static DateTime _startTime;
        private static bool _loadingActive = false;
        private static bool _fadeActive = false;
        private const double LoadingDelayMs = 2500.0; 

        public static string section { get; private set; }

        public static void Init(SettingsFile settings, string section)
        {
            LoadingFadeIn.section = section;
            _enable = settings.GetBoolean(section, "Loading Fade In", false);
            _duration = settings.GetUInteger(section, "Loading Fade In - Duration (MS)", 12000);

            if (_enable)
                Main.Log("script initialized...");
        }

        public static void IngameStartup()
        {
            if (!_enable)
                return;

            _firstFrame = true;
            _loadingActive = false;
            _fadeActive = false;
        }

        public static void Tick()
        {
            if (!_enable)
                return;

            if (_firstFrame)
            {
                int missionsComplete = GET_INT_STAT(253);

                if (missionsComplete > 0)
                {
                    _startTime = DateTime.UtcNow;
                    _loadingActive = true;
                }
                _firstFrame = false;
            }

            if (_loadingActive)
            {
                double elapsed = (DateTime.UtcNow - _startTime).TotalMilliseconds;

                if (elapsed < LoadingDelayMs)
                {
                    FORCE_LOADING_SCREEN(true);
                }
                else
                {
                    FORCE_LOADING_SCREEN(false);
                    _loadingActive = false;
                    _fadeActive = true;
                    _startTime = DateTime.UtcNow; 
                }
            }

            if (_fadeActive)
            {
                double elapsed = (DateTime.UtcNow - _startTime).TotalMilliseconds;
                if (elapsed < _duration)
                {
                    int alpha = 255 - (int)(255 * (elapsed / _duration));
                    if (alpha < 0) alpha = 0;
                    DRAW_RECT(0.5f, 0.5f, 1, 1, 0, 0, 0, alpha);
                }
                else
                {
                    _fadeActive = false;
                }
            }
        }
    }
}