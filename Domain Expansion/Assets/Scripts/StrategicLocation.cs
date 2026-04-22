using UnityEngine;

// Componente agregado dinámicamente por StrategicLocationManager a cada Tile estratégica
public class StrategicLocation : MonoBehaviour
{
    public enum LocationType
    {
        MinaCentral,
        FortalezaMayor,
        SantuarioAntiguo,
        PuertoComercial,
        TorreDeVigilancia
    }

    public LocationType locationType { get; set; }
    public bool isActivated  { get; private set; }
    public bool isUpgraded   { get; private set; }

    public Tile tile { get; private set; }

    void Awake() => tile = GetComponent<Tile>();

    // ── Costos de mejora ──────────────────────────
    public int UpgradeCost => locationType switch
    {
        LocationType.MinaCentral       => 4,
        LocationType.FortalezaMayor    => 5,
        LocationType.SantuarioAntiguo  => 4,
        LocationType.PuertoComercial   => 3,
        LocationType.TorreDeVigilancia => 4,
        _                              => 999
    };

    // ── Activación ────────────────────────────────
    public void Activate(PlayerData player)
    {
        isActivated = true;
        Debug.Log($"[StrategicLocation] {player.playerName} activó {locationType} en ({tile.gridX},{tile.gridZ})");
    }

    // ── Mejora ────────────────────────────────────
    public bool CanUpgrade(PlayerData player) =>
        isActivated && !isUpgraded &&
        tile.owner == player.owner &&
        player.currentDE >= UpgradeCost;

    public void Upgrade(PlayerData player)
    {
        player.SpendDE(UpgradeCost);
        isUpgraded = true;
        Debug.Log($"[StrategicLocation] {player.playerName} mejoró {locationType} — costo {UpgradeCost} DEs");
    }

    // ── Producción por turno ──────────────────────
    public int GetDEProduction(PlayerData player)
    {
        if (!isActivated || tile.owner != player.owner) return 0;
        return locationType switch
        {
            LocationType.MinaCentral      => isUpgraded ? 4 : 2,
            LocationType.SantuarioAntiguo => isUpgraded ? 3 : 2,
            _ => 0
        };
    }

    public int GetPowerProduction(PlayerData player)
    {
        if (!isActivated || tile.owner != player.owner) return 0;
        return locationType switch
        {
            LocationType.MinaCentral      => isUpgraded ? 1 : 0,
            LocationType.SantuarioAntiguo => isUpgraded ? 2 : 1,
            _ => 0
        };
    }

    // ── Modificadores de combate ──────────────────
    // Fortaleza Mayor: bonus al dado defensivo
    public int GetDefenseBonus()
    {
        if (!isActivated || locationType != LocationType.FortalezaMayor) return 0;
        return isUpgraded ? 3 : 2;
    }

    // Fortaleza Mayor mejorada: atacante pierde 1 Poder si falla
    public bool AttackerLosesPowerOnFail =>
        isActivated && isUpgraded && locationType == LocationType.FortalezaMayor;

    // ── Bonuses de combate ganado ─────────────────
    // Puerto Comercial: +1/+2 DE al ganar un enfrentamiento
    public int GetCombatWinDEBonus()
    {
        if (!isActivated || locationType != LocationType.PuertoComercial) return 0;
        return isUpgraded ? 2 : 1;
    }

    // Torre de Vigilancia: +1/+2 Poder al ganar un enfrentamiento
    public int GetCombatWinPowerBonus()
    {
        if (!isActivated || locationType != LocationType.TorreDeVigilancia) return 0;
        return isUpgraded ? 2 : 1;
    }
}
