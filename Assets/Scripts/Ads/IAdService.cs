using System;

namespace Match3.Ads
{
    /// <summary>Реклама для игры. Кроме этого интерфейса, игра о рекламной сети ничего не знает.</summary>
    public interface IAdService
    {
        /// <summary>Спрашивает согласие, где оно нужно, и загружает первый ролик.</summary>
        void Begin();
        /// <summary>Ролик загружен, его можно показать сейчас.</summary>
        bool Ready { get; }
        /// <summary>Показывает ролик. closed вызывается ровно один раз: закрыли, не показался или завис.</summary>
        void Show(Action closed);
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
        public bool PrivacyOptionsRequired => false;
        public void ShowPrivacyOptions() { }
    }

    public static class AdServices
    {
        public static IAdService Create(string androidUnit, string iosUnit)
        {
#if MATCH3_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
            return AdMobService.Create(UnityEngine.Debug.isDebugBuild ? AdMobService.TestAndroid : androidUnit);
#elif MATCH3_ADMOB && UNITY_IOS && !UNITY_EDITOR
            return AdMobService.Create(UnityEngine.Debug.isDebugBuild ? AdMobService.TestIos : iosUnit);
#else
            return new NoAds();
#endif
        }
    }
}
