using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pawtchwork
{
    // The game is free with every chapter open, and this is how it earns: one full-screen ad after every finished level
    // (the journey, the Daily Level and the Cat Show), from the first one on. It comes when the cats have fallen asleep
    // and before the win card with its "Next level" button (GameController9.cs), because Google Play forbids an ad at the
    // start of a level and AdMob asks for it ahead of any Next button. None during a level, on Start over, on Skip for
    // now or in the Nap Studio. The ads are Google AdMob's (AdMobAds.cs, with its ids in AdIds.cs). With no ad waiting
    // (no internet, or Google had none that is clean enough) the win card simply follows.
    public static class Ads
    {
        // something that can show one full-screen ad
        public interface IProvider
        {
            bool Ready { get; }
            void Show(Action opened, Action closed);     // opened: it covers the game now; closed: it is gone, or never came up
            void Tick();                                 // every frame: load the next ad when it is time
        }

        public static IProvider Provider;
        public static bool Up { get; private set; }      // an ad is on the screen or on its way: the back button waits

        const float GiveUp = 6f, FingerWait = 1f;

        // play mode in the editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Provider = null; Up = false; }

        // once, when the game starts; only phones have ads
        public static void Start()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (Provider != null) return;
            try
            {
                var admob = new AdMobAds();
                admob.Init();
                Provider = admob;
            }
            catch (Exception e) { Debug.LogWarning("[Ads] off: " + e.Message); }
#endif
        }

        public static void Tick() => Provider?.Tick();

        // The level is over and the cats are asleep: show the ad if one is waiting. It always comes to an end: an ad that
        // fails, or that never comes up, only costs a moment.
        public static IEnumerator AfterLevel()
        {
            Up = false;
            if (Provider == null || !Provider.Ready) yield break;
            Up = true;
            // a finger that is still down must not land on the ad
            for (float t = 0f; t < FingerWait && Touching; t += Time.unscaledDeltaTime) yield return null;
            bool opened = false, over = false;
            try { Provider.Show(() => opened = true, () => over = true); }
            catch (Exception e) { Debug.LogWarning("[Ads] failed: " + e.Message); over = true; }
            // the phone stops the game under an ad, so a touch that reaches the game means that the ad is gone
            for (float t = 0f; !over && !(opened ? Tapped : t > GiveUp); t += Mathf.Min(Time.unscaledDeltaTime, 0.5f)) yield return null;
            Up = false;
            if (opened) yield return new WaitForSecondsRealtime(0.4f);      // the sleeping cats again, then the photo
        }

        static bool Touching => Pointer.current != null && Pointer.current.press.isPressed;
        static bool Tapped => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
    }

    // when the next ad is asked for, so that one is waiting before a level ends and nothing is asked too often
    public static class AdTiming
    {
        // Google stops paying for an ad that waited an hour: one older than this is thrown away and loaded again
        static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(55);

        // is an ad loaded at this moment still good now? (a clock that was set back makes it stale, never fresh for ever)
        public static bool Fresh(DateTime loadedAt, DateTime now) => now >= loadedAt && now - loadedAt < FreshFor;

        // seconds to wait after this many failures in a row: 15, 30, 60 and so on, at most 10 minutes
        public static float RetryAfter(int failures)
        {
            float wait = 15f;
            for (int i = 1; i < failures && wait < 600f; i++) wait *= 2f;
            return Mathf.Min(600f, wait);
        }
    }
}
