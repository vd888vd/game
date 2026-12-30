using UnityEngine;

namespace Match3.Game
{
    /// <summary>
    /// Единственное место для настроек выпуска: Assets/Settings/GameSettings.asset. При сборке их применяет
    /// Assets/Scripts/Editor/ProjectSetup.cs; секреты и настоящие номера рекламы можно передать переменными окружения.
    /// </summary>
    [CreateAssetMenu(menuName = "Три в ряд/Настройки выпуска", fileName = "GameSettings")]
    public sealed class GameSettings : ScriptableObject
    {
        [Header("Приложение")]
        [Tooltip("Постоянный идентификатор в обоих магазинах. После первого выпуска его нельзя изменить.")]
        public string applicationId = "com.example.triviryad";
        public string productName = "Tisha's Garden";
        public string companyName = "Tisha's Garden";
        public string version = "1.0.0";
        [Tooltip("Растёт на единицу с каждой загрузкой в магазин")]
        public int buildNumber = 1;

        [Header("Реклама AdMob (сейчас тестовые номера Google)")]
        public string admobAndroidApp = "ca-app-pub-3940256099942544~3347511713";
        public string admobAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public string admobAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        public string admobIosApp = "ca-app-pub-3940256099942544~1458002511";
        public string admobIosInterstitial = "ca-app-pub-3940256099942544/4411468910";
        public string admobIosRewarded = "ca-app-pub-3940256099942544/1712485313";

        [Header("Полноэкранная реклама после «Сдаться» (стартовые числа, их стоит подобрать после выпуска)")]
        [Tooltip("С какого уровня она может появиться")]
        public int adFromLevel = 20;
        [Tooltip("На какой по счёту проигрыш; 0 выключает её совсем")]
        public int adEveryLosses = 3;

        [Header("Политика конфиденциальности")]
        [Tooltip("Полный адрес страницы. Пока пусто, кнопки в меню нет.")]
        public string privacyPolicyUrl = "";
    }
}
