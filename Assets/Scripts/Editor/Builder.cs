using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Match3.EditorTools
{
    /// <summary>
    /// Сборка из меню «Три в ряд» и из командной строки:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Match3.EditorTools.Builder.AndroidApk
    /// Ключ подписи Android берётся из переменных ANDROID_KEYSTORE_FILE, ANDROID_KEYSTORE_PASSWORD, ANDROID_KEY_ALIAS, ANDROID_KEY_PASSWORD.
    /// Без них сборка подписывается отладочным ключом: на телефон ставится, в магазин не принимается.
    /// </summary>
    public static class Builder
    {
        private const string TestAdMob = "3940256099942544";

        [MenuItem("Три в ряд/Собрать/APK для проверки на телефоне")]
        public static void AndroidApk() { Android(false, true); }

        [MenuItem("Три в ряд/Собрать/APK для выпуска")]
        public static void AndroidReleaseApk() { Android(false, false); }

        [MenuItem("Три в ряд/Собрать/AAB для Google Play")]
        public static void AndroidAab() { Android(true, false); }

        [MenuItem("Три в ряд/Собрать/Проект Xcode для iPhone")]
        public static void Ios() { Build(BuildTarget.iOS, Output("build/ios"), BuildOptions.None); }

        private static void Android(bool bundle, bool test)
        {
            bool signed = Sign();
            if (signed && !test) CheckRelease();
            EditorUserBuildSettings.buildAppBundle = bundle;
            string name = bundle ? "game.aab" : test ? "game-test.apk" : "game.apk";
            Build(BuildTarget.Android, Output("build/android/" + name), test ? BuildOptions.Development : BuildOptions.None);
        }

        private static bool Sign()
        {
            string file = ProjectSetup.Value("ANDROID_KEYSTORE_FILE", "");
            PlayerSettings.Android.useCustomKeystore = file != "";
            if (file == "") return false;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(file);
            PlayerSettings.Android.keystorePass = ProjectSetup.Value("ANDROID_KEYSTORE_PASSWORD", "");
            PlayerSettings.Android.keyaliasName = ProjectSetup.Value("ANDROID_KEY_ALIAS", "");
            PlayerSettings.Android.keyaliasPass = ProjectSetup.Value("ANDROID_KEY_PASSWORD", "");
            return true;
        }

        /// <summary>Подписанная сборка не должна уйти в магазин с заглушками.</summary>
        private static void CheckRelease()
        {
            var s = ProjectSetup.Settings();
            if (ProjectSetup.Value("GAME_APPLICATION_ID", s.applicationId).StartsWith("com.example")) throw new BuildFailedException("Укажите постоянный applicationId в " + ProjectSetup.SettingsPath);
            if (ProjectSetup.Value("ADMOB_ANDROID_APP", s.admobAndroidApp).Contains(TestAdMob) || ProjectSetup.Value("ADMOB_ANDROID_INTERSTITIAL", s.admobAndroidInterstitial).Contains(TestAdMob)) throw new BuildFailedException("Укажите свои номера AdMob: сейчас стоят тестовые");
            if (string.IsNullOrEmpty(ProjectSetup.Value("PRIVACY_POLICY_URL", s.privacyPolicyUrl))) throw new BuildFailedException("Укажите адрес политики конфиденциальности");
        }

        /// <summary>Путь из параметра -customBuildPath (его передаёт GitHub Actions) или свой.</summary>
        private static string Output(string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-customBuildPath");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        private static void Build(BuildTarget target, string path, BuildOptions options)
        {
            var settings = ProjectSetup.Settings();
            var saved = JsonUtility.ToJson(settings);
            try
            {
                // значения из окружения попадают в сборку, но не остаются в файле проекта
                settings.applicationId = ProjectSetup.Value("GAME_APPLICATION_ID", settings.applicationId);
                settings.admobAndroidApp = ProjectSetup.Value("ADMOB_ANDROID_APP", settings.admobAndroidApp);
                settings.admobAndroidInterstitial = ProjectSetup.Value("ADMOB_ANDROID_INTERSTITIAL", settings.admobAndroidInterstitial);
                settings.admobIosApp = ProjectSetup.Value("ADMOB_IOS_APP", settings.admobIosApp);
                settings.admobIosInterstitial = ProjectSetup.Value("ADMOB_IOS_INTERSTITIAL", settings.admobIosInterstitial);
                settings.privacyPolicyUrl = ProjectSetup.Value("PRIVACY_POLICY_URL", settings.privacyPolicyUrl);
                EditorUtility.SetDirty(settings);
                ProjectSetup.Apply();

                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                    target = target,
                    locationPathName = path,
                    options = options
                });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Сборка не удалась, ошибок: " + report.summary.totalErrors);
                Debug.Log($"Готово: {path}, {report.summary.totalSize / 1048576} МБ");
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(saved, settings);
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
