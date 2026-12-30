using System;

namespace Match3.Ads
{
    /// <summary>Реклама для игры. Кроме этого интерфейса, игра о рекламной сети ничего не знает.</summary>
    public interface IAdService
    {
        /// <summary>Спрашивает согласие, где оно нужно, и загружает рекламу заранее.</summary>
        void Begin();
        /// <summary>Полноэкранная реклама загружена, её можно показать сейчас.</summary>
        bool Ready { get; }
        /// <summary>Показывает полноэкранную рекламу. closed вызывается ровно один раз: закрыли, не показалась или зависла.</summary>
        void Show(Action closed);
        /// <summary>Ролик за награду загружен, его можно предложить игроку.</summary>
        bool RewardReady { get; }
        /// <summary>Показывает ролик за награду. closed вызывается ровно один раз; true, только если сеть подтвердила награду.</summary>
        void ShowReward(Action<bool> closed);
        /// <summary>По правилам страны игрока в меню нужна кнопка «Настройки рекламы».</summary>
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions();
    }

    /// <summary>Рекламы нет: так игра ведёт себя в редакторе и пока пакет AdMob не установлен.</summary>
    public sealed class NoAds : IAdService
    {
        public void Begin() { }
        public bool Ready => false;
        public void Show(Action closed) { closed(); }
        public bool RewardReady => false;
        public void ShowReward(Action<bool> closed) { closed(false); }
        public bool PrivacyOptionsRequired => false;
        public void ShowPrivacyOptions() { }
    }

    /// <summary>Номера рекламных блоков одной платформы.</summary>
    public struct AdUnits
    {
        public string Interstitial, Rewarded;
        public AdUnits(string interstitial, string rewarded) { Interstitial = interstitial; Rewarded = rewarded; }
    }

    public static class AdServices
    {
        public static IAdService Create(AdUnits android, AdUnits ios)
        {
#if MATCH3_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
            return AdMobService.Create(UnityEngine.Debug.isDebugBuild ? AdMobService.TestAndroid : android);
#elif MATCH3_ADMOB && UNITY_IOS && !UNITY_EDITOR
            return AdMobService.Create(UnityEngine.Debug.isDebugBuild ? AdMobService.TestIos : ios);
#else
            return new NoAds();
#endif
        }
    }
}
