using HarmonyLib;
using UnityEngine;

namespace GKEnergyDrain
{
    /// <summary>
    /// The sleep after a drain lasts until 6 in the morning. The game wakes the Keeper as soon as energy and health are full;
    /// here that wake-up waits for the morning. Everything else about the sleep is the game's own, and the Keeper can still
    /// be woken by hand at any moment.
    /// </summary>
    [HarmonyPatch]
    public static class LongSleep
    {
        const float Morning = 0.25f;       // 6:00, when the game stops calling it night
        const float MaxRealSeconds = 90f;  // a whole day takes 45: past this something is wrong, so let the Keeper wake

        /// <summary>Set by the button, for the next sleep only.</summary>
        public static bool Armed;

        static double _target;
        static float _started;

        /// <summary>Days since the start of the game, with the time of day as the fraction.</summary>
        static double Now => MainGame.me.save.day + (double)TimeOfDay.me.GetTimeK();

        static double NextMorning(double now)
        {
            double t = System.Math.Floor(now) + Morning;
            return t > now ? t : t + 1;
        }

        /// <summary>In-game hours from now to the next morning.</summary>
        public static int HoursLeft => Mathf.Max(1, Mathf.RoundToInt((float)((NextMorning(Now) - Now) * 24)));

        [HarmonyPatch(typeof(SleepGUI), nameof(SleepGUI.Open), typeof(GJCommons.VoidDelegate), typeof(GJCommons.VoidDelegate), typeof(GJCommons.VoidDelegate), typeof(GJCommons.VoidDelegate))]
        [HarmonyPrefix]
        static void Open(SleepGUI __instance)
        {
            if (!Armed || __instance.is_shown) return;
            _target = NextMorning(Now);
            _started = Time.unscaledTime;
        }

        // Esc or the controller's back button: the player wants to get up
        [HarmonyPatch(typeof(SleepGUI), "OnPressedBack"), HarmonyPrefix]
        static void Back() => Armed = false;

        [HarmonyPatch(typeof(SleepGUI), "WakeUp"), HarmonyPrefix]
        static bool WakeUp()
        {
            if (!Armed) return true;
            bool sleepOn = Now < _target
                && !LazyInput.GetKeyDown(GameKey.Interaction)
                && Time.unscaledTime - _started < MaxRealSeconds
                && !EnvironmentEngine.me.IsTimeStopped();
            if (sleepOn) return false;
            Armed = false;
            Plugin.Log.LogInfo("Woke up on day " + MainGame.me.save.day + " at " + Mathf.FloorToInt(TimeOfDay.me.GetTimeK() * 24f) + ":00 after " + Mathf.RoundToInt(Time.unscaledTime - _started) + " s.");
            return true;
        }
    }
}
