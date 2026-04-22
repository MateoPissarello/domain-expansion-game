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
        RefreshVisuals();
    }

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