using UnityEngine;
using FischlWorks_FogWar;

public class FogOfWar : MonoBehaviour
{
    public static FogOfWar Instance { get; private set; }

    private csFogWar fogWar;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        fogWar = GetComponent<csFogWar>();
    }

    // Devuelve true si la posición es visible (o si FogOfWar no está activo)
    public bool IsVisible(Vector3 worldPos)
    {
        if (fogWar == null) return true;
        if (!fogWar.CheckWorldGridRange(worldPos)) return true;
        return fogWar.CheckVisibility(worldPos, 0);
    }

    public bool IsTileVisible(Tile tile) => IsVisible(tile.transform.position);
}
