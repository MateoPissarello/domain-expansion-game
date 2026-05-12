using UnityEngine;

public class Tile : MonoBehaviour
{
    public enum TileType
    {
        Normal,
        DilemaMoral,      // activa carta de dilema
        EventoMundo,      // activa carta de evento
        Estrategica       // ubicación fija especial
    }
    public enum TileOwner { None, Hero, Villain }

    public enum BuildingType { None, Aldea, Ciudad }

    [Header("Estado")]
    public TileType type = TileType.Normal;
    public TileOwner owner = TileOwner.None;
    public BuildingType buildingType { get; private set; } = BuildingType.None;
    public bool hasBuilding => buildingType != BuildingType.None;

    [Header("Posición en el Grid")]
    public int gridX;
    public int gridZ;

    // Token que está parado en esta casilla (si hay uno)
    public PlayerToken occupant { get; private set; }

    private Renderer tileRenderer;
<<<<<<< HEAD
    [HideInInspector] public TileVisualConfig visualConfig;
=======
>>>>>>> a1c1bb5e1d108fb24397616d7307bede293c0868
    private GameObject buildingVisual;

    // ── Colores ───────────────────────────────────
    private static readonly Color colorNormal = new Color(0.55f, 0.76f, 0.29f);
    private static readonly Color colorSpecial = new Color(0.95f, 0.80f, 0.20f);
    private static readonly Color colorEmpty = new Color(0.35f, 0.35f, 0.35f);
    private static readonly Color colorReachable = new Color(0.3f, 0.8f, 1.0f);   // azul claro
    private static readonly Color colorSelected = new Color(1.0f, 1.0f, 0.2f);   // amarillo

    public bool isHighlighted { get; private set; }

    void Awake()
    {
        tileRenderer = GetComponent<Renderer>();
    }

    // ── Visuals ───────────────────────────────────
    public void RefreshVisuals()
<<<<<<< HEAD
  {
      if (tileRenderer == null || isHighlighted) return;

      Material baseMat = type switch
      {
          TileType.DilemaMoral => visualConfig?.matDilema,
          TileType.EventoMundo => visualConfig?.matEvento,
          TileType.Estrategica => visualConfig?.matEstrategica,
          _                    => visualConfig?.matNormal,
      };

      if (baseMat != null)
      {
          tileRenderer.material = new Material(baseMat);

          if (owner != TileOwner.None && visualConfig != null)
          {
              Color baseColor = tileRenderer.material.color;
              Color tint = owner == TileOwner.Hero ? visualConfig.heroTint : visualConfig.villainTint;
              tileRenderer.material.color = Color.Lerp(baseColor, tint, visualConfig.tintStrength);
          }
      }
      else
      {
          // fallback si no hay config asignada
          Color baseColor = type switch
          {
              TileType.DilemaMoral => new Color(0.8f, 0.3f, 0.8f),
              TileType.EventoMundo => new Color(0.3f, 0.6f, 1.0f),
              TileType.Estrategica => new Color(1.0f, 0.4f, 0.1f),
              _ => new Color(0.55f, 0.76f, 0.29f)
          };
          tileRenderer.material.color = owner switch
          {
              TileOwner.Hero    => Color.Lerp(baseColor, new Color(1f, 0.9f, 0.2f), 0.45f),
              TileOwner.Villain => Color.Lerp(baseColor, new Color(0.3f, 0.4f, 1f), 0.45f),
              _                 => baseColor,
          };
      }
  }
=======
    {
        if (tileRenderer == null) return;
        if (isHighlighted) return;

        Color baseColor = type switch
        {
            TileType.DilemaMoral => new Color(0.8f, 0.3f, 0.8f),  // morado
            TileType.EventoMundo => new Color(0.3f, 0.6f, 1.0f),  // azul
            TileType.Estrategica => new Color(1.0f, 0.4f, 0.1f),  // naranja
            _ => new Color(0.55f, 0.76f, 0.29f) // verde normal
        };

        Color finalColor = owner switch
        {
            TileOwner.Hero => Color.Lerp(baseColor, new Color(1f, 0.9f, 0.2f), 0.45f),
            TileOwner.Villain => Color.Lerp(baseColor, new Color(0.3f, 0.4f, 1f), 0.45f),
            _ => baseColor,
        };

        tileRenderer.material.color = finalColor;

    }
>>>>>>> a1c1bb5e1d108fb24397616d7307bede293c0868

    public void SetHighlight(bool reachable)
    {
        isHighlighted = true;
        tileRenderer.material.color = reachable ? colorReachable : colorSelected;
    }

    public void ClearHighlight()
    {
        isHighlighted = false;
        RefreshVisuals();
    }

    public void OnHoverEnter()
    {
        if (!isHighlighted)
            tileRenderer.material.color = Color.white;
    }

    public void OnHoverExit()
    {
        if (!isHighlighted)
            RefreshVisuals();
    }

    // ── Ocupante ──────────────────────────────────
    public void SetOccupant(PlayerToken token) => occupant = token;
    public void ClearOccupant() => occupant = null;
    public bool IsOccupied() => occupant != null;


    // ── Edificio ──────────────────────────────────
    public void SetBuilding(BuildingType type)
    {
        buildingType = type;
        RefreshBuildingVisual();
        RefreshVisuals();
    }

<<<<<<< HEAD
void RefreshBuildingVisual()
  {
      if (buildingVisual != null)
      {
          Destroy(buildingVisual);
          buildingVisual = null;
      }
      if (buildingType == BuildingType.None) return;

      float topY = transform.position.y + transform.localScale.y / 2f;

      GameObject prefab = buildingType == BuildingType.Aldea
          ? visualConfig?.aldeaPrefab
          : visualConfig?.ciudadPrefab;

      if (prefab != null)
      {
          buildingVisual = Instantiate(prefab, transform);
          buildingVisual.transform.position = new Vector3(transform.position.x, topY + 0.3f, transform.position.z);

          float scale = buildingType == BuildingType.Aldea ? 0.5f : 0.2f;
          buildingVisual.transform.localScale = new Vector3(scale, scale, scale * 5f);
          buildingVisual.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

          foreach (var col in buildingVisual.GetComponentsInChildren<Collider>())
              Destroy(col);
      }
  }
=======
    void RefreshBuildingVisual()
    {
        if (buildingVisual != null)
        {
            Destroy(buildingVisual);
            buildingVisual = null;
        }
        if (buildingType == BuildingType.None) return;

        float topY = transform.position.y + transform.localScale.y / 2f;

        if (buildingType == BuildingType.Aldea)
        {
            buildingVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            buildingVisual.transform.position = new Vector3(transform.position.x, topY + 0.18f, transform.position.z);
            buildingVisual.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
            buildingVisual.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            buildingVisual.GetComponent<Renderer>().material.color = new Color(0.55f, 0.3f, 0.1f);
        }
        else if (buildingType == BuildingType.Ciudad)
        {
            buildingVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            buildingVisual.transform.position = new Vector3(transform.position.x, topY + 0.35f, transform.position.z);
            buildingVisual.transform.localScale = new Vector3(0.22f, 0.35f, 0.22f);
            buildingVisual.GetComponent<Renderer>().material.color = new Color(1f, 0.82f, 0.1f);
        }

        Destroy(buildingVisual.GetComponent<Collider>());
        buildingVisual.transform.SetParent(transform);
        buildingVisual.name = $"BuildingVisual_{buildingType}";
    }
>>>>>>> a1c1bb5e1d108fb24397616d7307bede293c0868

    // ── Dueño ─────────────────────────────────────
    public void SetOwner(TileOwner newOwner)
    {
        owner = newOwner;
        RefreshVisuals();
    }

    // ── Distancia Manhattan ───────────────────────
    public int ManhattanDistance(Tile other)
    {
        return Mathf.Abs(gridX - other.gridX) + Mathf.Abs(gridZ - other.gridZ);
    }
}