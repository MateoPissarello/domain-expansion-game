using UnityEngine;
using System.Collections.Generic;

public class StrategicLocationManager : MonoBehaviour
{
    public static StrategicLocationManager Instance { get; private set; }

    private readonly List<StrategicLocation> locations = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        // Encontrar todas las casillas estratégicas y asignar tipo aleatorio (Fisher-Yates)
        var strategicTiles = new List<Tile>();
        foreach (Tile t in GridManager.Instance.grid)
            if (t.type == Tile.TileType.Estrategica)
                strategicTiles.Add(t);

        var types = new List<StrategicLocation.LocationType>
        {
            StrategicLocation.LocationType.MinaCentral,
            StrategicLocation.LocationType.FortalezaMayor,
            StrategicLocation.LocationType.SantuarioAntiguo,
            StrategicLocation.LocationType.PuertoComercial,
            StrategicLocation.LocationType.TorreDeVigilancia
        };
        Shuffle(types);

        int count = Mathf.Min(strategicTiles.Count, types.Count);
        for (int i = 0; i < count; i++)
        {
            var loc = strategicTiles[i].gameObject.AddComponent<StrategicLocation>();
            loc.locationType = types[i];
            locations.Add(loc);
            Debug.Log($"[StrategicLocationManager] ({strategicTiles[i].gridX},{strategicTiles[i].gridZ}) → {types[i]}");
        }

        Debug.Log($"[StrategicLocationManager] {locations.Count} ubicaciones inicializadas.");
    }

    // ── Producción por turno ──────────────────────
    public int ProduceDEs(PlayerData player)
    {
        int total = 0;
        foreach (var loc in locations) total += loc.GetDEProduction(player);
        return total;
    }

    public int ProducePower(PlayerData player)
    {
        int total = 0;
        foreach (var loc in locations) total += loc.GetPowerProduction(player);
        return total;
    }

    // ── Combate ───────────────────────────────────
    // Bonus defensivo acumulado del jugador (Fortaleza Mayor)
    public int GetDefenseBonus(PlayerData defender)
    {
        int bonus = 0;
        foreach (var loc in locations)
            if (loc.tile.owner == defender.owner)
                bonus = Mathf.Max(bonus, loc.GetDefenseBonus());
        return bonus;
    }

    public bool DefenderHasUpgradedFortaleza(PlayerData defender)
    {
        foreach (var loc in locations)
            if (loc.tile.owner == defender.owner && loc.AttackerLosesPowerOnFail)
                return true;
        return false;
    }

    // Bonus de DE al ganar combate (Puerto Comercial)
    public int GetCombatWinDEBonus(PlayerData winner)
    {
        int total = 0;
        foreach (var loc in locations)
            if (loc.tile.owner == winner.owner)
                total += loc.GetCombatWinDEBonus();
        return total;
    }

    // Bonus de Poder al ganar combate (Torre de Vigilancia)
    public int GetCombatWinPowerBonus(PlayerData winner)
    {
        int total = 0;
        foreach (var loc in locations)
            if (loc.tile.owner == winner.owner)
                total += loc.GetCombatWinPowerBonus();
        return total;
    }

    // ── Activación / Mejora ───────────────────────
    // Llamado por TileResolver al caer en casilla estratégica libre
    public void Activate(Tile tile, PlayerData player)
    {
        var loc = tile.GetComponent<StrategicLocation>();
        loc?.Activate(player);
    }

    // Llamado por TileResolver al caer en propia casilla estratégica activada
    public bool TryUpgrade(Tile tile, PlayerData player)
    {
        var loc = tile.GetComponent<StrategicLocation>();
        if (loc == null || !loc.CanUpgrade(player)) return false;
        loc.Upgrade(player);
        return true;
    }

    public StrategicLocation GetLocation(Tile tile) => tile.GetComponent<StrategicLocation>();

    // ── Fisher-Yates ──────────────────────────────
    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
