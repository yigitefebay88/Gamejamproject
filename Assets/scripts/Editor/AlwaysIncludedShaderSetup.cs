#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Oyun shader'lari sahnelerde/materyallerde referans verilmeden sadece runtime'da
    /// Shader.Find ile cagriliyor. Build sirasinda Unity kullanilmayan shader'lari ayikladigi
    /// icin Shader.Find null donuyor ve new Material(null) patliyor (siyah ekran).
    /// Bu betik gereken shader'lari Graphics Settings > Always Included Shaders listesine
    /// otomatik ekler, boylece build'e dahil edilirler.
    /// </summary>
    [InitializeOnLoad]
    public static class AlwaysIncludedShaderSetup
    {
        private const string GraphicsSettingsPath = "ProjectSettings/GraphicsSettings.asset";

        private static readonly string[] RequiredShaders =
        {
            // Projeye ait ozel shader'lar (Assets/Shaders).
            "BatEcho/BlackOccluder",
            "BatEcho/SonarDot",
            "BatEcho/WaveRing",
            "BatEcho/ExitPortal",
            "Yanki/RealisticOcean",

            // Kodda fallback olarak kullanilan URP / dahili shader'lar.
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "Standard",
        };

        static AlwaysIncludedShaderSetup()
        {
            EditorApplication.delayCall += EnsureShadersIncluded;
        }

        [MenuItem("Yanki/Shadeleri Build'e Ekle (Always Included)")]
        private static void EnsureShadersIncluded()
        {
            Object[] graphicsSettingsAssets = AssetDatabase.LoadAllAssetsAtPath(GraphicsSettingsPath);
            if (graphicsSettingsAssets == null || graphicsSettingsAssets.Length == 0)
            {
                Debug.LogWarning("[Yanki] GraphicsSettings.asset bulunamadi; shader'lar Always Included listesine eklenemedi.");
                return;
            }

            var serialized = new SerializedObject(graphicsSettingsAssets[0]);
            SerializedProperty list = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (list == null || !list.isArray)
            {
                Debug.LogWarning("[Yanki] m_AlwaysIncludedShaders alani bulunamadi.");
                return;
            }

            var existing = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                Object entry = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (entry != null)
                    existing.Add(entry);
            }

            int added = 0;
            foreach (string shaderName in RequiredShaders)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    Debug.LogWarning($"[Yanki] Shader bulunamadi, atlaniyor: {shaderName}");
                    continue;
                }

                if (existing.Contains(shader))
                    continue;

                int index = list.arraySize;
                list.InsertArrayElementAtIndex(index);
                list.GetArrayElementAtIndex(index).objectReferenceValue = shader;
                existing.Add(shader);
                added++;
            }

            if (added > 0)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Yanki] {added} shader Always Included Shaders listesine eklendi. Build artik shader'lari icerecek.");
            }
        }
    }
}
#endif
