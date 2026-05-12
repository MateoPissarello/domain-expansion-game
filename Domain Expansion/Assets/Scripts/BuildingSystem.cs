using UnityEngine;
using System.Collections.Generic;

public class BuildingSystem : MonoBehaviour
{
    public static BuildingSystem Instance { get; private set; }

    public const int ALDEA_COST   = 3;
    public const int CIUDAD_COST  = 9;  // subió de 6→9 porque ahora produce +1 Poder/turno pasivo
    public const int EXPAND_COST  = 1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ── Producción ────────────────────────────────
    // Llamado al inicio de cada turno por TurnManager
    public int ProducePower(PlayerData player)
    {
        int total = 0;
        foreach (Tile t in GridManager.Instance.grid)
            if (t.owner == player.owner && t.buildingType == Tile.BuildingType.Ciudad)
                total += 1;
        return total;
    }

    public int ProduceDEs(PlayerData player, bool skipAldeas = false, bool doubleCiudades = false)
    {
        int total = 0;
        foreach (Tile t in GridManager.Instance.grid)
        {
            if (t.owner != player.owner) continue;
            if (t.buildingType == Tile.BuildingType.Aldea && !skipAldeas)
                total += 1;
            if (t.buildingType == Tile.BuildingType.Ciudad)
                total += doubleCiudades ? 6 : 3;
        }
        return total;
    }

    // ── Construcción ──────────────────────────────
    // Construir aldea en casilla propia vacía
    public bool BuildAldea(Tile tile, PlayerData player)
    {
        int cost = Mathf.Max(0, ALDEA_COST - TurnManager.Instance.buildingDiscountThisTurn);

        if (!CanBuildAldea(tile, player) || player.currentDE < cost)
        {
            Debug.LogWarning($"[BuildingSystem] {player.playerName} no puede construir aldea en ({tile.gridX},{tile.gridZ})");
            return false;
        }

        player.SpendDE(cost);
        tile.SetBuilding(Tile.BuildingType.Aldea);
        player.AddPower(1);
        Debug.Log($"[BuildingSystem] {player.playerName} construyó Aldea en ({tile.gridX},{tile.gridZ}) — costo {cost} DEs, +1 Poder");
        return true;
    }

    // Mejorar aldea a ciudad
    public bool UpgradeToCiudad(Tile tile, PlayerData player)
    {
        int cost = Mathf.Max(0, CIUDAD_COST - TurnManager.Instance.buildingDiscountThisTurn);

        if (!CanUpgrade(tile, player) || player.currentDE < cost)
        {
            Debug.LogWarning($"[BuildingSystem] {player.playerName} no puede mejorar a ciudad en ({tile.gridX},{tile.gridZ})");
            return false;
        }

        player.SpendDE(cost);
        tile.SetBuilding(Tile.BuildingType.Ciudad);
        player.AddPower(3);
        Debug.Log($"[BuildingSystem] {player.playerName} mejoró a Ciudad en ({tile.gridX},{tile.gridZ}) — costo {cost} DEs, +3 Poder");
        return true;
    }

    // Expandir territorio desde una ciudad hacia casilla adyacente
    public bool ExpandFromCity(Tile cityTile, Tile targetTile, PlayerData player)
    {
        if (!CanExpand(cityTile, targetTile, player))
        {
            Debug.LogWarning($"[BuildingSystem] {player.playerName} no puede expandir a ({targetTile.gridX},{targetTile.gridZ})");
            return false;
        }

        player.SpendDE(EXPAND_COST);

        Tile.TileOwner rival = player.owner == Tile.TileOwner.Hero
            ? Tile.TileOwner.Villain : Tile.TileOwner.Hero;

        if (targetTile.owner == rival)
        {
            Debug.Log($"[BuildingSystem] Expansión a casilla rival → iniciando combate");
            CombatSystem.Instance.StartCombat(targetTile, player);
        }
        else
        {
            targetTile.SetOwner(player.owner);
            player.AddPower(1);
            Debug.Log($"[BuildingSystem] {player.playerName} expandió territorio a ({targetTile.gridX},{targetTile.gridZ}) +1 Poder");
        }
        return true;
    }

    // ── Setup inicial ─────────────────────────────
    // Llamado por TurnManager/GameSetup al inicio de partida
    public void PlaceStartingBuildings(Tile heroTile, Tile villainTile)
    {
        PlaceCity(heroTile, TurnManager.Instance.hero);
        PlaceCity(villainTile, TurnManager.Instance.villain);

        PlaceAdjacentAldea(heroTile, TurnManager.Instance.hero);
        PlaceAdjacentAldea(villainTile, TurnManager.Instance.villain);
    }

    // ── Validaciones ──────────────────────────────
    public bool CanBuildAldea(Tile tile, PlayerData player) =>
        tile.owner == player.owner &&
        tile.type != Tile.TileType.Estrategica &&
        tile.buildingType == Tile.BuildingType.None &&
        player.currentDE >= ALDEA_COST;

    public bool CanUpgrade(Tile tile, PlayerData player) =>
        tile.owner == player.owner &&
        tile.type != Tile.TileType.Estrategica &&
        tile.buildingType == Tile.BuildingType.Aldea &&
        player.currentDE >= CIUDAD_COST;

    public bool CanExpand(Tile cityTile, Tile targetTile, PlayerData player)
    {
        if (cityTile.owner != player.owner) return false;
        if (cityTile.buildingType != Tile.BuildingType.Ciudad) return false;
        if (player.currentDE < EXPAND_COST) return false;

        List<Tile> neighbors = GridManager.Instance.GetNeighbors(cityTile);
        return neighbors.Contains(targetTile);
    }

    // Obtener todas las ciudades de un jugador (para la acción de expansión)
    public List<Tile> GetCities(PlayerData player)
    {
        var cities = new List<Tile>();
        foreach (Tile t in GridManager.Instance.grid)
            if (t.owner == player.owner && t.buildingType == Tile.BuildingType.Ciudad)
                cities.Add(t);
        return cities;
    }

    // ── Helpers privados ──────────────────────────
    void PlaceCity(Tile tile, PlayerData player)
    {
        tile.SetOwner(player.owner);
        tile.SetBuilding(Tile.BuildingType.Ciudad);
        Debug.Log($"[BuildingSystem] Ciudad inicial en ({tile.gridX},{tile.gridZ}) para {player.playerName}");
    }

    void PlaceAdjacentAldea(Tile origin, PlayerData player)
    {
        foreach (Tile neighbor in GridManager.Instance.GetNeighbors(origin))
        {
            if (neighbor.owner == Tile.TileOwner.None)
            {
                neighbor.SetOwner(player.owner);
                neighbor.SetBuilding(Tile.BuildingType.Aldea);
                Debug.Log($"[BuildingSystem] Aldea inicial en ({neighbor.gridX},{neighbor.gridZ}) para {player.playerName}");
                return;
            }
        }
    }
}
