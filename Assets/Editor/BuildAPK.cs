// ============================================================================
// GRINNERS — СБОРКА ANDROID APK ОДНОЙ КНОПКОЙ.
//
//   Вариант 1 (меню Unity):  Grinners → Собрать Android APK (один файл)
//   Вариант 2 (ком. строка): Unity -batchmode -nographics -projectPath <путь>
//                            -executeMethod BuildAPK.Build -logFile build.log
//   (без -quit: метод сам вызывает EditorApplication.Exit после сборки)
//
// Все настройки Android выставляются программно — вручную в Player Settings
// ничего трогать не нужно:
//   • IL2CPP + ARM64 (64-битный APK, ставится на любой Android 7.0+)
//   • Landscape, package com.grinners.game, min API 24 / target API 34
// Результат: build/Grinners_Mobile/Grinners.apk
//            + копия в Downloads/Grinners_APK/Grinners.apk
// ============================================================================
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildAPK
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Grinners/Собрать Android APK (один файл)")]
    public static void MenuBuildApk() => RunBuild(false);

    [MenuItem("Grinners/Собрать Android AAB (для Google Play)")]
    public static void MenuBuildAab() => RunBuild(true);

    /// <summary>
    /// Точка входа для -executeMethod BuildAPK.Build.
    /// В batchmode метод вызывается до полной инициализации AssetDatabase, из-за
    /// чего Bee/TypeDb может зависнуть на «Compiling Scripts». Откладываем запуск
    /// на следующий кадр и выходим сами — поэтому -quit в командной строке не нужен.
    /// </summary>
    public static void Build()
    {
        EditorApplication.delayCall += () =>
        {
            int exit = 0;
            try
            {
                RunBuild(false);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                exit = 1;
            }
            finally
            {
                if (Application.isBatchMode) EditorApplication.Exit(exit);
            }
        };
    }

    /// <summary>Точка входа для GitHub Actions (GameCI): без delayCall и без выхода из редактора.</summary>
    public static void CiBuild() => RunBuild(false);

    static void RunBuild(bool bundle)
    {
        // 1) сцена в Build Settings
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        // 2) идентичность проекта
        PlayerSettings.companyName = "Grinners";
        PlayerSettings.productName = "GRINNERS";
        PlayerSettings.applicationIdentifier = "com.grinners.game";
        PlayerSettings.bundleVersion = "1.1.0";

        // 3) платформа Android
        // APK и AAB — на IL2CPP/ARM64: только он даёт 64-битный APK, который
        // ставится на современные телефоны (Mono на Android умеет лишь ARMv7).
        // Аварийный вариант 32-битной сборки: переменная среды GRINNERS_MONO=1.
        bool forceMono = Environment.GetEnvironmentVariable("GRINNERS_MONO") == "1";
        var backend = forceMono ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, backend);
        PlayerSettings.SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.Android,
            Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android,
            bundle ? ManagedStrippingLevel.Low : ManagedStrippingLevel.Disabled);
        PlayerSettings.Android.targetArchitectures = forceMono
            ? AndroidArchitecture.ARMv7
            : AndroidArchitecture.ARM64;
        // если нужны и старые 32-битные устройства — раскомментировать:
        // PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMeabiV7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        // bundle-флаг учитываем при выборе имени файла (APK/AAB); для APK по умолчанию false

        // 4) сборка
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outDir = Path.Combine(projectRoot, "build", "Grinners_Mobile");
        Directory.CreateDirectory(outDir);
        string outFile = Path.Combine(outDir, bundle ? "Grinners.aab" : "Grinners.apk");

        var options = BuildOptions.None;
        EditorUserBuildSettings.buildAppBundle = bundle;
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, outFile, BuildTarget.Android, options);
        if (report == null || report.summary.result != BuildResult.Succeeded)
        {
            string err = "Сборка не удалась: " + (report != null ? report.summary.result.ToString() : "нет отчёта");
            Debug.LogError("[BuildAPK] " + err);
            throw new Exception(err);
        }

        float mb = report.summary.totalSize / (1024f * 1024f);

        // копия в отдельную папку рядом с проектом: Downloads/Grinners_APK
        string externalDir = Path.GetFullPath(Path.Combine(projectRoot, "..", "Grinners_APK"));
        Directory.CreateDirectory(externalDir);
        string externalFile = Path.Combine(externalDir, Path.GetFileName(outFile));
        try { File.Copy(outFile, externalFile, true); }
        catch (Exception e) { Debug.LogWarning("[BuildAPK] copy: " + e.Message); externalFile = outFile; }

        Debug.Log("[BuildAPK] Готово: " + outFile + "  (" + mb.ToString("0.0") + " МБ)");
        Debug.Log("[BuildAPK] Отдельная папка: " + externalFile);
        try { EditorUtility.RevealInFinder(externalFile); } catch { /* не все ОС */ }
    }
}
#endif
