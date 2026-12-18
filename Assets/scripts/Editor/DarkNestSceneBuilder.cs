#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Yanki.Levels.DarkNestLevel;

namespace Yanki.Editor
{
    public static class DarkNestSceneBuilder
    {
        private const string MaterialsDir = "Assets/Materials";
        private const string ScenePath = "Assets/Scenes/DarkNestLevel.unity";

        [MenuItem("Tools/Yanki/Prens Baykuşun Şatosu Levelini Oluştur")]
        public static void BuildDarkNestScene()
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

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 180f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var volGo = new GameObject("SonarBloomVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            string profilePath = "Assets/Settings/DarkNestVolumeProfile.asset";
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

            var levelGo = new GameObject("DarkNestLevelController");
            var ctrl = levelGo.AddComponent<DarkNestLevelController>();
            ctrl.blackOccluderMaterial = blackMat;
            ctrl.sonarDotMaterial = dotMat;
            ctrl.waveRingMaterial = ringMat;
            ctrl.requiredTreasures = 5;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Yanki] Karanlık Bölüm 1 hazır: {ScenePath}");
        }

        private static void EnsureFolder(string parent, string name)
        {
            string full = Path.Combine(parent, name).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static Material CreateOrLoadMaterial(string path, string shaderName, System.Action<Material> configure)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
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
