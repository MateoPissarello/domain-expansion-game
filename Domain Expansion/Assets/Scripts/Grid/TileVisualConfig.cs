using UnityEngine;

  [CreateAssetMenu(fileName = "TileVisualConfig", menuName = "DEitas/TileVisualConfig")]
  public class TileVisualConfig : ScriptableObject
  {
      public Material matNormal;
      public Material matDilema;
      public Material matEvento;
      public Material matEstrategica;

      public Color heroTint    = new Color(1f, 0.9f, 0.2f, 1f);
      public Color villainTint = new Color(0.3f, 0.4f, 1f, 1f);
      [Range(0f, 1f)]
      public float tintStrength = 0.45f;

        [Header("Prefabs de Edificios")]
    public GameObject aldeaPrefab;
    public GameObject ciudadPrefab;
  }

