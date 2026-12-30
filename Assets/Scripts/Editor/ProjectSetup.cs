using System;
using System.IO;
using Match3.Core;
using Match3.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D;
using UnityEngine;

namespace Match3.EditorTools
{
    /// <summary>
    /// Переносит Assets/Settings/GameSettings.asset в настройки Unity и плагина AdMob: идентификатор, версию, портрет,
    /// IL2CPP, иконки. Срабатывает само при открытии проекта и перед каждой сборкой; вручную: меню «Три в ряд».
    /// </summary>
    public static class ProjectSetup
    {
        public const string SettingsPath = "Assets/Settings/GameSettings.asset";
        public const string AdMobSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        private const string AtlasPath = "Assets/Settings/Sprites.spriteatlasv2";
        private const string DoneKey = "match3-setup-done";

        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            if (Application.isBatchMode || SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);
            EditorApplication.delayCall += Apply;
        }

        public static GameSettings Settings()
        {
            var s = AssetDatabase.LoadAssetAtPath<GameSettings>(SettingsPath);
            if (s == null) throw new BuildFailedException("Нет файла " + SettingsPath);
            return s;
        }

        /// <summary>
        /// Значение из переменной окружения или из файла build.env в корне проекта (строки ИМЯ=значение; файл пишет GitHub Actions,
        /// в репозиторий он не попадает). Если нигде не задано, берётся значение из файла настроек.
        /// </summary>
        public static string Value(string variable, string fromFile)
        {
            string v = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(v) && File.Exists("build.env"))
                foreach (var line in File.ReadAllLines("build.env"))
                    if (line.StartsWith(variable + "=", StringComparison.Ordinal)) v = line.Substring(variable.Length + 1);
            return string.IsNullOrWhiteSpace(v) ? fromFile : v.Trim();
        }

        [MenuItem("Три в ряд/Применить настройки выпуска")]
        public static void Apply()
        {
            var s = Settings();
            PlayerSettings.companyName = s.companyName;
            PlayerSettings.productName = s.productName;
            PlayerSettings.bundleVersion = Value("GAME_VERSION", s.version);
            string id = Value("GAME_APPLICATION_ID", s.applicationId), number = Value("GAME_BUILD_NUMBER", s.buildNumber.ToString());
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, id);
            PlayerSettings.Android.bundleVersionCode = int.Parse(number);
            PlayerSettings.iOS.buildNumber = number;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma; // как в исходных рисунках: полупрозрачность смешивается так же
            PlayerSettings.SplashScreen.backgroundColor = new Color(.498f, .816f, .961f);

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; // требование Google Play с 31 августа 2026
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            string team = Value("APPLE_TEAM_ID", "");
            if (team != "") PlayerSettings.iOS.appleDeveloperTeamID = team;

            UseOldInput();
            Icons();
            AdMob(s);
            Atlas();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Игра ловит касания через Input Manager; в новых проектах он бывает выключен.</summary>
        private static void UseOldInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var p = so.FindProperty("activeInputHandler");
            if (p == null || p.intValue == 0) return;
            p.intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.LogWarning("Включён Input Manager. Чтобы касания заработали в редакторе, перезапустите его один раз.");
        }

        private static void Icons()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/icon.png");
            if (icon == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#if UNITY_ANDROID
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/icon_background.png");
            var front = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/icon_foreground.png");
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var i in adaptive) i.SetTextures(back, front);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, adaptive);
#endif
        }

        private static void AdMob(GameSettings s)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(AdMobSettingsPath);
            if (all.Length == 0 || all[0] == null) { Debug.LogWarning("Настройки AdMob не найдены: пакет com.google.ads.mobile ещё не установлен"); return; }
            var so = new SerializedObject(all[0]);
            void Set(string field, string value) { var p = so.FindProperty(field); if (p != null) p.stringValue = value; }
            Set("adMobAndroidAppId", Value("ADMOB_ANDROID_APP", s.admobAndroidApp));
            Set("adMobIOSAppId", Value("ADMOB_IOS_APP", s.admobIosApp));
            Set("userLanguage", "ru");
            Set("userTrackingUsageDescription", "Разрешение помогает показывать рекламу, которая вам ближе. Без него реклама останется, но случайная.");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Складывает мелкие картинки в один атлас, чтобы поле рисовалось за несколько вызовов.</summary>
        private static void Atlas()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            if (!File.Exists(AtlasPath))
            {
                var folders = new UnityEngine.Object[] { Folder("Tiles"), Folder("Board"), Folder("Fx"), Folder("Icons"), Folder("Ui") };
                var atlas = new SpriteAtlasAsset();
                atlas.Add(folders);
                SpriteAtlasAsset.Save(atlas, AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath);
            }
            // Image рисует прямоугольник картинки целиком: повёрнутые и плотно уложенные соседи попали бы в кадр
            var importer = AssetImporter.GetAtPath(AtlasPath) as SpriteAtlasImporter;
            if (importer == null) { Debug.LogWarning("Атлас не создан: " + AtlasPath); return; }
            var packing = importer.packingSettings;
            if (!packing.enableRotation && !packing.enableTightPacking) return;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            importer.packingSettings = packing;
            importer.SaveAndReimport();
        }

        private static UnityEngine.Object Folder(string name) => AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Art/" + name);

        [MenuItem("Три в ряд/Проверить уровни")]
        public static void CheckLevels()
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/levels.json");
            var catalog = new LevelCatalog(JsonUtility.FromJson<LevelFile>(text.text));
            for (int n = 1; n <= catalog.Count; n++) new Match(catalog.Get(n), new Rng((uint)n));
            Debug.Log($"Уровней: {catalog.Count}, ошибок нет");
        }

        [MenuItem("Три в ряд/Стереть сохранение")]
        public static void ClearSave() { PlayerPrefs.DeleteAll(); }
    }
}
