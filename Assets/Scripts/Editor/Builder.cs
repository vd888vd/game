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
    /// Ключ подписи Android берётся из переменных окружения (или из файла build.env) ANDROID_KEYSTORE_FILE, ANDROID_KEYSTORE_PASSWORD,
    /// ANDROID_KEY_ALIAS, ANDROID_KEY_PASSWORD.
    /// Без них сборка подписывается отладочным ключом: на телефон ставится, в магазин не принимается.
    /// </summary>
    public static class Builder
    {
        private const string TestAdMob = "3940256099942544";

        [MenuItem("Три в ряд/Собрать/APK для проверки на телефоне")]
        public static void AndroidApk() { Android(true, false, true); }

        [MenuItem("Три в ряд/Собрать/APK для выпуска")]
        public static void AndroidReleaseApk() { Android(true, false, false); }

        [MenuItem("Три в ряд/Собрать/AAB для Google Play")]
        public static void AndroidAab() { Android(false, true, false); }

        /// <summary>APK и AAB за один запуск Unity: так собирает GitHub Actions.</summary>
        public static void AndroidBoth() { Android(true, true, false); }

        [MenuItem("Три в ряд/Собрать/Проект Xcode для iPhone")]
        public static void Ios()
        {
            var problem = Problem(false);
            if (problem != null) Debug.LogWarning("Для App Store ещё рано: " + problem);
            Build(BuildTarget.iOS, Output("build/iOS/iOS"), BuildOptions.None);
        }

        private static void Android(bool apk, bool bundle, bool test)
        {
            string problem = Sign() && !test ? Problem(true) : null;
            if (problem != null) throw new BuildFailedException(problem); // подписанная сборка не должна уйти в магазин с заглушками
            var options = test ? BuildOptions.Development : BuildOptions.None;
            string path = Output("build/Android/" + (test ? "game-test.apk" : "game.apk"));
            if (apk)
            {
                EditorUserBuildSettings.buildAppBundle = false;
                Build(BuildTarget.Android, Path.ChangeExtension(path, ".apk"), options);
            }
            if (bundle)
            {
                EditorUserBuildSettings.buildAppBundle = true;
                Build(BuildTarget.Android, Path.ChangeExtension(path, ".aab"), options);
            }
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

        /// <summary>Что в настройках осталось временным, или null, если всё заполнено.</summary>
        private static string Problem(bool android)
        {
            var s = ProjectSetup.Settings();
            string app = android ? ProjectSetup.Value("ADMOB_ANDROID_APP", s.admobAndroidApp) : ProjectSetup.Value("ADMOB_IOS_APP", s.admobIosApp);
            string unit = android ? ProjectSetup.Value("ADMOB_ANDROID_INTERSTITIAL", s.admobAndroidInterstitial) : ProjectSetup.Value("ADMOB_IOS_INTERSTITIAL", s.admobIosInterstitial);
            if (ProjectSetup.Value("GAME_APPLICATION_ID", s.applicationId).StartsWith("com.example")) return "укажите постоянный applicationId в " + ProjectSetup.SettingsPath;
            string video = android ? ProjectSetup.Value("ADMOB_ANDROID_REWARDED", s.admobAndroidRewarded) : ProjectSetup.Value("ADMOB_IOS_REWARDED", s.admobIosRewarded);
            if (app.Contains(TestAdMob) || unit.Contains(TestAdMob) || video.Contains(TestAdMob)) return "укажите свои номера AdMob, сейчас стоят тестовые";
            if (string.IsNullOrEmpty(ProjectSetup.Value("PRIVACY_POLICY_URL", s.privacyPolicyUrl))) return "укажите адрес политики конфиденциальности в " + ProjectSetup.SettingsPath;
            return null;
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
            if (EditorUserBuildSettings.activeBuildTarget != target) throw new BuildFailedException($"Сначала переключите платформу: File → Build Profiles → {target} → Switch Platform, затем соберите ещё раз");
            var settings = ProjectSetup.Settings();
            string saved = JsonUtility.ToJson(settings), savedAdMob = File.Exists(ProjectSetup.AdMobSettingsPath) ? File.ReadAllText(ProjectSetup.AdMobSettingsPath) : null;
            try
            {
                // значения из окружения попадают в сборку, но не остаются в файле проекта
                settings.applicationId = ProjectSetup.Value("GAME_APPLICATION_ID", settings.applicationId);
                settings.admobAndroidApp = ProjectSetup.Value("ADMOB_ANDROID_APP", settings.admobAndroidApp);
                settings.admobAndroidInterstitial = ProjectSetup.Value("ADMOB_ANDROID_INTERSTITIAL", settings.admobAndroidInterstitial);
                settings.admobAndroidRewarded = ProjectSetup.Value("ADMOB_ANDROID_REWARDED", settings.admobAndroidRewarded);
                settings.admobIosRewarded = ProjectSetup.Value("ADMOB_IOS_REWARDED", settings.admobIosRewarded);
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
                // сюда Apply записал настоящие номера AdMob: в открытом репозитории им не место
                if (savedAdMob != null)
                {
                    File.WriteAllText(ProjectSetup.AdMobSettingsPath, savedAdMob);
                    AssetDatabase.ImportAsset(ProjectSetup.AdMobSettingsPath, ImportAssetOptions.ForceUpdate);
                }
            }
        }
    }
}
