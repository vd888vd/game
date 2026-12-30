#if MATCH3_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Match3.Ads
{
    /// <summary>
    /// Google AdMob: согласие через Google UMP, затем два вида рекламы, загруженные заранее: полноэкранная и ролик за награду.
    /// Плагин зовёт обработчики из своих потоков, поэтому всё, что касается игры, переносится в основной.
    /// </summary>
    public sealed class AdMobService : MonoBehaviour, IAdService
    {
        // Общие тестовые номера Google: в отладочной сборке показываются только они, настоящую рекламу в тестах показывать нельзя.
        public static readonly AdUnits TestAndroid = new AdUnits("ca-app-pub-3940256099942544/1033173712", "ca-app-pub-3940256099942544/5224354917");
        public static readonly AdUnits TestIos = new AdUnits("ca-app-pub-3940256099942544/4411468910", "ca-app-pub-3940256099942544/1712485313");

        private AdSlot full, reward;
        private bool started;

        public static AdMobService Create(AdUnits units)
        {
            AdSlot.Main = Main;
            var go = new GameObject("Ads");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<AdMobService>();
            s.full = new FullSlot(units.Interstitial);
            s.reward = new RewardSlot(units.Rewarded);
            return s;
        }

        private static void Main(Action action) { MobileAdsEventExecutor.ExecuteInUpdate(action); }

        /* ---------- согласие и запуск ---------- */

        public void Begin()
        {
            MobileAdsEventExecutor.Initialize();
            ConsentInformation.Update(new ConsentRequestParameters(), error => Main(() =>
            {
                if (error != null) { Debug.LogWarning("Согласие: " + error.Message); StartAds(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => Main(() =>
                {
                    if (formError != null) Debug.LogWarning("Окно согласия: " + formError.Message);
                    StartAds();
                }));
            }));
            StartAds(); // согласие с прошлого запуска уже может быть
        }

        private void StartAds()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G });
            MobileAds.Initialize(_ => Main(() => { full.Load(); reward.Load(); }));
        }

        /* ---------- показ ---------- */

        public bool Ready => full.Ready;
        public void Show(Action closed) { full.Show(_ => closed()); }

        public bool RewardReady => reward.Ready;
        public void ShowReward(Action<bool> closed) { reward.Show(closed); }

        private void Update() { full.Tick(); reward.Tick(); }

        /* ---------- настройки согласия ---------- */

        public bool PrivacyOptionsRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error => { if (error != null) Main(() => Debug.LogWarning("Настройки рекламы: " + error.Message)); });
        }
    }

    internal sealed class FullSlot : AdSlot
    {
        private InterstitialAd ad;
        public FullSlot(string unit) : base(unit) { }
        protected override bool CanShow => ad != null && ad.CanShowAd();
        protected override void Present() { ad.Show(); }
        protected override void Destroy() { ad?.Destroy(); ad = null; }

        protected override void Request(Action<bool> result)
        {
            InterstitialAd.Load(Unit, new AdRequest(), (a, error) =>
            {
                bool ok = error == null && a != null;
                if (ok)
                {
                    ad = a;
                    a.OnAdFullScreenContentOpened += Opened;
                    a.OnAdFullScreenContentClosed += () => Closed(false);
                    a.OnAdFullScreenContentFailed += _ => Failed();
                }
                result(ok);
            });
        }
    }

    internal sealed class RewardSlot : AdSlot
    {
        private RewardedAd ad;
        public RewardSlot(string unit) : base(unit) { }
        protected override bool CanShow => ad != null && ad.CanShowAd();
        protected override void Present() { ad.Show(_ => Earned()); }
        protected override void Destroy() { ad?.Destroy(); ad = null; }

        protected override void Request(Action<bool> result)
        {
            RewardedAd.Load(Unit, new AdRequest(), (a, error) =>
            {
                bool ok = error == null && a != null;
                if (ok)
                {
                    ad = a;
                    a.OnAdFullScreenContentOpened += Opened;
                    a.OnAdFullScreenContentClosed += () => Closed(true);
                    a.OnAdFullScreenContentFailed += _ => Failed();
                }
                result(ok);
            });
        }
    }
}
#endif
