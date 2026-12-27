using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using ZombieDefense.App;
using ZombieDefense.View;

namespace ZombieDefense.Editor
{
    /// <summary>Ayarları, malzemeleri ve sahneyi koddan kurar. Yeniden çalıştırmak güvenlidir.</summary>
    public static class ProjectSetup
    {
        private const string Dir = "Assets/Settings", ScenePath = "Assets/Scenes/Oyun.unity";

        [MenuItem("Zombi/Projeyi kur")]
        public static void Run()
        {
#if !ENABLE_INPUT_SYSTEM
            throw new BuildFailedException("Yeni girdi sistemi kapalı, haritada dokunma çalışmaz. Player Settings > Active Input Handling: Input System Package seçip editörü yeniden aç.");
#else
            Directory.CreateDirectory(Dir); Directory.CreateDirectory("Assets/Scenes"); AssetDatabase.Refresh();
            Player(); Pipeline(); Scene(Materials(), Panel()); AssetDatabase.SaveAssets(); Debug.Log("Proje kuruldu: " + ScenePath);
#endif
        }

        private static void Player()
        {
            PlayerSettings.companyName = "ZombieDefense"; PlayerSettings.productName = "Zombi Ev Savunması"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.zombiedefense.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        private static T LoadOrCreate<T>(string path, System.Func<T> make) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a != null) return a; a = make(); AssetDatabase.CreateAsset(a, path); return a;
        }

        private static void Pipeline()
        {
            var renderer = LoadOrCreate(Dir + "/Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            var urp = LoadOrCreate(Dir + "/URP.asset", () => UniversalRenderPipelineAsset.Create(renderer));
            urp.msaaSampleCount = 2; urp.shadowDistance = 60; urp.supportsHDR = false; EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp; int current = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; } QualitySettings.SetQualityLevel(current, false);
        }

        private static GameAssets Materials()
        {
            var a = LoadOrCreate(Dir + "/GameAssets.asset", () => ScriptableObject.CreateInstance<GameAssets>());
            a.Lit = LoadOrCreate(Dir + "/Lit.mat", () => { var m = new Material(Find("Universal Render Pipeline/Simple Lit")) { enableInstancing = true }; m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); return m; });
            a.Crowd = LoadOrCreate(Dir + "/Crowd.mat", () => new Material(Find("ZombieDefense/Crowd")) { enableInstancing = true }); a.Overlay = LoadOrCreate(Dir + "/Overlay.mat", () => new Material(Find("ZombieDefense/Overlay"))); EditorUtility.SetDirty(a); return a;
        }
        private static Shader Find(string name) { var s = Shader.Find(name); if (s == null) throw new BuildFailedException("Shader yok: " + name); return s; }

        private static PanelSettings Panel()
        {
            var p = LoadOrCreate(Dir + "/Panel.asset", () => ScriptableObject.CreateInstance<PanelSettings>()); p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Game/UI/Runtime.tss"); if (p.themeStyleSheet == null) throw new BuildFailedException("Runtime.tss yüklenemedi");
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 800); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = 1f; EditorUtility.SetDirty(p); return p;
        }

        private static void Scene(GameAssets assets, PanelSettings panel)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.2f, 0.23f); cam.fieldOfView = 38; cam.farClipPlane = 220; cam.nearClipPlane = 1;
            var rig = new GameObject("Kamera kolu").AddComponent<CameraRig>(); cam.transform.SetParent(rig.transform); rig.Camera = cam;
            var doc = new GameObject("Arayüz").AddComponent<UIDocument>(); doc.panelSettings = panel; var run = new GameObject("Oyun").AddComponent<GameRunner>(); run.Assets = assets; run.Rig = rig; run.Document = doc;
            EditorSceneManager.SaveScene(scene, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }

    public static class ApkBuilder
    {
        /// <summary>Bilgisayarda ekran görüntüsü denemesi için hızlı derleme: -otomatik klasör ile çalıştırılır.</summary>
        public static void BuildDesktop()
        {
            var args = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(args, "-cikti"); // başka yere derlemek için
            ProjectSetup.Run(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Oyun.unity" }, locationPathName = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Build/Masaustu/Zombi.exe", target = BuildTarget.StandaloneWindows64 });
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new BuildFailedException($"Masaüstü derlemesi başarısız: {r.summary.totalErrors} hata");
        }

        [MenuItem("Zombi/APK üret")]
        public static void Build()
        {
            ProjectSetup.Run(); Directory.CreateDirectory("Build"); EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Oyun.unity" }, locationPathName = "Build/ZombiEvSavunmasi.apk", target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC });
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new BuildFailedException($"APK üretilemedi: {r.summary.totalErrors} hata"); Debug.Log($"APK hazır: {r.summary.outputPath}, {r.summary.totalSize / 1048576} MB");
        }
    }
}
