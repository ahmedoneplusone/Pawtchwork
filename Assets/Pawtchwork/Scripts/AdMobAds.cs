#if UNITY_ANDROID || UNITY_IOS
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace Pawtchwork
{
    // Google AdMob's full-screen ad, kept clean. Every request carries the two limits set in Init: the G rating (all ages)
    // and child treatment, which also turns off ads chosen from what a person does elsewhere and keeps the phone's
    // advertising id out of the request, so the game never asks to track. Topics (dating, social casino...) are blocked on
    // AdMob's website, not here. The same as in Save the Dates.
    //
    // Google calls back on its own threads; everything that touches the game goes through ExecuteInUpdate.
    public sealed class AdMobAds : Ads.IProvider
    {
        InterstitialAd _ad;
        DateTime _loadedAt;
        bool _started, _loading, _showing;
        int _failures;
        float _retryAt;

        static bool Android => Application.platform == RuntimePlatform.Android;

        public void Init()
        {
            // before Initialize, so that no request ever goes out without them
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.G,
                AgeRestrictedTreatment = AgeRestrictedTreatment.Child,
                PublisherFirstPartyIdEnabled = false,           // no id of the player for the ads, not even one of our own
            });
            MobileAds.SetiOSAppPauseOnBackground(true);         // the game and its music stop under an ad, as they do on Android
            MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => _started = true));
        }

        public bool Ready => _ad != null && !_showing && _ad.CanShowAd() && AdTiming.Fresh(_loadedAt, DateTime.UtcNow);

        // keeps one ad waiting: loads the first, the next after each one shown, and again after a failure or an hour
        public void Tick()
        {
            if (!_started || _loading || _showing) return;
            if (_ad != null)
            {
                if (AdTiming.Fresh(_loadedAt, DateTime.UtcNow)) return;
                _ad.Destroy();
                _ad = null;
            }
            if (Time.realtimeSinceStartup >= _retryAt) Load();
        }

        void Load()
        {
            _loading = true;
            InterstitialAd.Load(AdIds.Interstitial(Android), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    _retryAt = Time.realtimeSinceStartup + AdTiming.RetryAfter(++_failures);
                    Debug.Log("[Ads] none this time: " + (error != null ? error.GetMessage() : "nothing came"));
                    return;
                }
                _failures = 0;
                _ad = ad;
                _loadedAt = DateTime.UtcNow;
            }));
        }

        public void Show(Action opened, Action closed)
        {
            var ad = _ad;
            _ad = null;
            _showing = true;
            void Over() => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (!_showing) return;                          // closed and failed can both come
                _showing = false;
                ad.Destroy();
                closed?.Invoke();
            });
            ad.OnAdFullScreenContentOpened += opened;
            ad.OnAdFullScreenContentClosed += Over;
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.Log("[Ads] did not open: " + error.GetMessage());
                Over();
            };
            // somebody who turned the game's music and sounds off does not want an ad to shout either
            MobileAds.SetApplicationMuted(SaveData.MusicVol <= 0.001f && SaveData.SfxVol <= 0.001f);
            try { ad.Show(); }
            catch { _showing = false; throw; }                  // Ads goes on without it, and the next ad still loads
        }
    }
}
#endif
