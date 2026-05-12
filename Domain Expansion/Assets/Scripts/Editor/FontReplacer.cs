#if UNITY_EDITOR
  using UnityEditor;
  using UnityEngine;
  using TMPro;

  public class FontReplacer : EditorWindow
  {
      [MenuItem("Tools/Reemplazar Fuente TMP")]
      static void ReplaceFont()
      {
          // Ajustar la ruta al nombre exacto de tu Font Asset
          TMP_FontAsset newFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
              "Assets/Fonts/Cinzel-Medium SDF.asset");

          if (newFont == null)
          {
              Debug.LogError("No se encontró el Font Asset. Verificá la ruta.");
              return;
          }

          TextMeshProUGUI[] allTexts = FindObjectsByType<TextMeshProUGUI>(
              FindObjectsInactive.Include, FindObjectsSortMode.None);

          foreach (var t in allTexts)
          {
              t.font = newFont;
              EditorUtility.SetDirty(t);
          }

          Debug.Log($"Fuente actualizada en {allTexts.Length} elementos TMP.");
      }
  }
  #endif