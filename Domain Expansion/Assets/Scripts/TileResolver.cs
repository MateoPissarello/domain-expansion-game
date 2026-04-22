using UnityEngine;

public class TileResolver : MonoBehaviour
{
    public static TileResolver Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Punto de entrada: llamado por PlayerToken al agotar los pasos
    public void Resolve(Tile tile, PlayerData player)
    {
        Tile.TileOwner rival = player.owner == Tile.TileOwner.Hero
            ? Tile.TileOwner.Villain
            : Tile.TileOwner.Hero;

        if (tile.owner == rival)
        {
            ResolveRivalTile(tile, player);
            return;
        }

        if (tile.owner == player.owner)
        {
            ResolveOwnTile(tile, player);
            return;
        }

        // Casilla sin dueño → dominar y aplicar efecto del tipo
        ClaimTile(tile, player);
        ApplyTileTypeEffect(tile, player);
    }

    // ── Casilla sin dueño ─────────────────────────
    void ClaimTile(Tile tile, PlayerData player)
    {
        tile.SetOwner(player.owner);
        player.AddDE(1);
        int powerGain = (tile.type == Tile.TileType.Normal) ? 1 : 2;
        player.AddPower(powerGain);
        Debug.Log($"[TileResolver] {player.playerName} dominó {tile.type} ({tile.gridX},{tile.gridZ}) → +1 DE, +{powerGain} Poder");
    }

    void ApplyTileTypeEffect(Tile tile, PlayerData player)
    {
        switch (tile.type)
        {
            case Tile.TileType.DilemaMoral:
                CardSystem.Instance?.DrawMoralDilemma(player);
                break;

            case Tile.TileType.EventoMundo:
                CardSystem.Instance?.DrawWorldEvent();
                break;

            case Tile.TileType.Estrategica:
                StrategicLocationManager.Instance?.Activate(tile, player);
                break;
        }
    }

    // ── Casilla propia ────────────────────────────
    void ResolveOwnTile(Tile tile, PlayerData player)
    {
        if (tile.type == Tile.TileType.Estrategica)
        {
            var loc = StrategicLocationManager.Instance?.GetLocation(tile);
            if (loc != null && loc.isActivated && !loc.isUpgraded)
                Debug.Log($"[TileResolver] Mejora disponible: {loc.locationType} (costo {loc.UpgradeCost} DEs) — pendiente UI");
            else
                Debug.Log($"[TileResolver] {player.playerName} en ubicación estratégica propia ya mejorada.");
        }
        else
            Debug.Log($"[TileResolver] {player.playerName} en casilla propia ({tile.gridX},{tile.gridZ}) → construcción disponible (pendiente UI)");
    }

    // ── Casilla rival ─────────────────────────────
    void ResolveRivalTile(Tile tile, PlayerData player)
    {
        Debug.Log($"[TileResolver] {player.playerName} en casilla rival ({tile.gridX},{tile.gridZ}) → iniciando combate");
        CombatSystem.Instance.StartCombat(tile, player);
    }
}
