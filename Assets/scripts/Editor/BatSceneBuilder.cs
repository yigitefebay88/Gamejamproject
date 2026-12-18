#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BatEcho.Editor
{
    public static class BatSceneBuilder
    {
        private const string MaterialsDir = "Assets/Materials";
        private const string ScenePath = "Assets/Scenes/BatEchoScene.unity";

        [MenuItem("Tools/Yarasa Simülatörü/Sahneyi ve Materyalleri Oluştur")]
        public static void BuildCaveScene()
        {
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Scenes");

            Material blackMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/BlackOccluder.mat",
                "BatEcho/BlackOccluder",
                m => m.SetColor("_BaseColor", Color.black)
            );
            Material dotMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/SonarDot.mat",
                "BatEcho/SonarDot",
                m =>
                {
                    m.SetFloat("_GlowSharpness", 2.6f);
                    m.SetFloat("_CoreBoost", 1.6f);
                }
            );
            Material ringMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/WaveRing.mat",
                "BatEcho/WaveRing",
                m => m.SetColor("_Color", new Color(0.2f, 0.72f, 1.0f, 0.22f))
            );

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Pitch-black environment settings
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;

            // Main camera with URP HDR + Post Processing enabled
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 200f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            // Subtle Bloom Volume so fresh sonar blue dots glow beautifully on black
            var volGo = new GameObject("SonarBloomVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            string profilePath = "Assets/Settings/BatEchoVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 0.85f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.48f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.58f;
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            vol.sharedProfile = profile;

            // Game Manager wired with saved material assets (ensures shaders are included in builds)
            var gmGo = new GameObject("BatGameManager");
            var gm = gmGo.AddComponent<BatGameManager>();
            gm.blackOccluderMaterial = blackMat;
            gm.sonarDotMaterial = dotMat;
            gm.waveRingMaterial = ringMat;
            gm.caveSeed = 42;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Yarasa Simülatörü] Sahne ve materyaller hazır: {ScenePath}");
        }

        private static void EnsureFolder(string parent, string name)
        {
            string full = Path.Combine(parent, name).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static Material CreateOrLoadMaterial(string path, string shaderName, System.Action<Material> configure)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    Debug.LogError($"Shader bulunamadı: {shaderName}");
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                mat = new Material(shader);
                configure?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                configure?.Invoke(mat);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
#endif
