using System;
using System.IO;
using Rantau.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rantau.EditorTools
{
    public static class RantauProjectTools
    {
        const string Settings = "Assets/Settings", ScenePath = "Assets/Scenes/Main.unity";

        /// <summary>Aman dijalankan ulang: aset yang sudah ada tidak ditimpa.</summary>
        [MenuItem("Rantau/1. Setup Project")]
        public static void Setup()
        {
            foreach (var dir in new[] { Settings, "Assets/Scenes", "Assets/Resources" }) Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            SetupPipeline();
            SetupMaterial("GreyboxLit", "Universal Render Pipeline/Simple Lit");
            SetupMaterial("GreyboxNeon", "Universal Render Pipeline/Unlit");
            SetupPlayer();
            SetupScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Setup selesai. Bila Unity belum memakai Input System, tutup dan buka lagi proyek ini sekali.");
        }

        static void SetupPipeline()
        {
            const string path = Settings + "/MobileURP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (urp == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Settings + "/MobileRenderer.asset");
                urp = UniversalRenderPipelineAsset.Create(renderer);
                urp.supportsHDR = true; // bloom neon
                urp.msaaSampleCount = 2;
                urp.renderScale = 0.9f;
                urp.shadowDistance = 35;
                AssetDatabase.CreateAsset(urp, path);
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
        }

        static void SetupMaterial(string name, string shaderName)
        {
            var path = "Assets/Resources/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader URP belum terimpor. Tunggu impor paket selesai, lalu ulangi.");
            AssetDatabase.CreateAsset(new Material(shader) { enableInstancing = true }, path);
        }

        static void SetupPlayer()
        {
            PlayerSettings.companyName = "Rantau";
            PlayerSettings.productName = "Rantau 3D";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
#pragma warning disable 618
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            if (PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) != "com.rantau.rantau3d")
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.rantau.rantau3d");
#pragma warning restore 618
            // Tidak ada API publik untuk "Active Input Handling"; 1 = Input System saja.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var exists = File.Exists(ScenePath);
            var scene = exists ? EditorSceneManager.OpenScene(ScenePath) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!exists) new GameObject("Game").AddComponent<GameManager>();
            // Kabut dinyalakan saat bermain, tetapi build membuang shader-nya bila scene tidak memakainya.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Rantau/2. Validasi GameData")]
        public static void ValidateData()
        {
            var errors = GameCatalog.Load(p => File.ReadAllText("Assets/GameData/Resources/GameData/" + p + ".json")).Validate();
            foreach (var e in errors) Debug.LogError("GameData: " + e);
            if (errors.Count > 0) throw new BuildFailedException(errors.Count + " kesalahan di GameData.");
            Debug.Log("GameData valid.");
        }

        [MenuItem("Rantau/3. Build APK (Development)")]
        public static void BuildApk()
        {
            ValidateData();
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Rantau3D.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build APK gagal.");
            Debug.Log("APK: Builds/Rantau3D.apk");
        }

        public static void BuildAndroidRelease()
        {
            Setup();
            ValidateData();
            Directory.CreateDirectory("Builds");
            Build(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Rantau3D.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
        }

        public static void BuildWebGL()
        {
            Setup();
            ValidateData();
            Directory.CreateDirectory("Builds");
            Build(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
        }

        static void Build(BuildPlayerOptions options)
        {
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Build {options.target} gagal: {report.summary.result}.");
        }
    }
}
