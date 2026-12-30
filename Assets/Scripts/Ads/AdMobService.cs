#if MATCH3_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Match3.Ads
{
    /// <summary>
    /// Google AdMob: согласие через Google UMP, затем полноэкранный ролик, загруженный заранее.
    /// Плагин зовёт обработчики из своих потоков, поэтому всё, что касается игры, переносится в основной.
    /// </summary>
    public sealed class AdMobService : MonoBehaviour, IAdService
    {
        // Общие тестовые номера Google: в отладочной сборке показываются только они, настоящую рекламу в тестах показывать нельзя.
        public const string TestAndroid = "ca-app-pub-3940256099942544/1033173712";
        public const string TestIos = "ca-app-pub-3940256099942544/4411468910";

        private const float FreshSeconds = 55 * 60; // загруженный ролик годен час
        private const float StuckSeconds = 6;       // столько ждём, пока ролик появится

        private string unit;
        private InterstitialAd ad;
        private float loadedAt, retryAt = -1, showDeadline = -1;
        private int failures;
        private bool started, loading;
        private Action closed;

        public static AdMobService Create(string unit)
        {
            var go = new GameObject("Ads");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<AdMobService>();
            s.unit = unit;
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
            MobileAds.Initialize(_ => Main(LoadAd));
        }

        /* ---------- ролик ---------- */

        private void LoadAd()
        {
            if (loading || ad != null) return;
            loading = true;
            retryAt = -1;
            InterstitialAd.Load(unit, new AdRequest(), (loaded, error) => Main(() =>
            {
                loading = false;
                if (error != null || loaded == null)
                {
                    // 10, 20, 40 … секунд, но не реже раза в пять минут
                    retryAt = Time.realtimeSinceStartup + Mathf.Min(300, 10 * Mathf.Pow(2, failures++));
                    return;
                }
                failures = 0;
                ad = loaded;
                loadedAt = Time.realtimeSinceStartup;
                ad.OnAdFullScreenContentOpened += () => Main(() => showDeadline = -1);
                ad.OnAdFullScreenContentClosed += () => Main(Finish);
                ad.OnAdFullScreenContentFailed += _ => Main(Finish);
            }));
        }

        public bool Ready => ad != null && ad.CanShowAd() && Time.realtimeSinceStartup - loadedAt < FreshSeconds;

        public void Show(Action done)
        {
            if (!Ready) { done(); Drop(); return; }
            closed = done;
            showDeadline = Time.realtimeSinceStartup + StuckSeconds;
            ad.Show();
        }

        private void Finish()
        {
            showDeadline = -1;
            var done = closed;
            closed = null;
            Drop();
            done?.Invoke();
        }

        private void Drop()
        {
            ad?.Destroy();
            ad = null;
            if (started) LoadAd();
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (retryAt >= 0 && now >= retryAt) LoadAd();
            if (showDeadline >= 0 && now >= showDeadline) Finish(); // ролик так и не открылся: игра не должна застрять
            if (ad != null && closed == null && now - loadedAt >= FreshSeconds) Drop();
        }

        /* ---------- настройки согласия ---------- */

        public bool PrivacyOptionsRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error => { if (error != null) Main(() => Debug.LogWarning("Настройки рекламы: " + error.Message)); });
        }
    }
}
#endif
