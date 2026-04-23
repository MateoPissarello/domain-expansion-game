using UnityEngine;
using UnityEngine.Events;

public class CombatSystem : MonoBehaviour
{
    public static CombatSystem Instance { get; private set; }

    // UI puede suscribirse para mostrar el resultado del combate
    public UnityEvent<CombatResult> onCombatResolved;

    public struct CombatResult
    {
        public PlayerData attacker;
        public PlayerData defender;
        public int attackRoll;
        public int defenseRoll;
        public bool attackerWon;
        public Tile tile;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Llamado por TileResolver al caer en casilla rival
    public void StartCombat(Tile tile, PlayerData attacker)
    {

        if (TurnManager.Instance.blockCombatThisTurn)
        {
            Debug.Log("[CombatSystem] Combate bloqueado este turno (Alianza Temporal / Paz Forzada)");
            return;
        }
        PlayerData defender = GetRival(attacker);
        ResolveCombat(tile, attacker, defender);
    }

    void ResolveCombat(Tile tile, PlayerData attacker, PlayerData defender)
    {
        int defenseBonus = StrategicLocationManager.Instance?.GetDefenseBonus(defender) ?? 0;
        if (defenseBonus > 0)
            Debug.Log($"[Combate] {defender.playerName} tiene Fortaleza Mayor (+{defenseBonus} al dado)");

        int attackRoll;
        int defenseRoll;

        do
        {
            attackRoll  = DiceSystem.Instance.RollForCombat();
            defenseRoll = DiceSystem.Instance.RollForCombat() + defenseBonus;
            Debug.Log($"[Combate] {attacker.playerName} tira {attackRoll} — {defender.playerName} tira {defenseRoll}");
        }
        while (attackRoll == defenseRoll);

        bool attackerWon = attackRoll > defenseRoll;

        if (attackerWon)
        {
            tile.SetOwner(attacker.owner);
            attacker.AddDE(2);
            attacker.AddPower(1);

            // Bonuses de ubicaciones estratégicas del atacante
            int deBonus    = StrategicLocationManager.Instance?.GetCombatWinDEBonus(attacker) ?? 0;
            int powerBonus = StrategicLocationManager.Instance?.GetCombatWinPowerBonus(attacker) ?? 0;
            if (deBonus > 0)    attacker.AddDE(deBonus);
            if (powerBonus > 0) attacker.AddPower(powerBonus);

            Debug.Log($"[Combate] ¡{attacker.playerName} GANA! Toma ({tile.gridX},{tile.gridZ}) +2 DE +1 Poder");
        }
        else
        {
            Debug.Log($"[Combate] {defender.playerName} DEFIENDE. Casilla ({tile.gridX},{tile.gridZ}) se mantiene.");

            // Fortaleza Mayor mejorada: atacante pierde 1 Poder
            if (StrategicLocationManager.Instance?.DefenderHasUpgradedFortaleza(defender) == true)
            {
                attacker.RemovePower(1);
                Debug.Log($"[Combate] Fortaleza Mayor mejorada: {attacker.playerName} pierde 1 Poder");
            }
        }

        onCombatResolved?.Invoke(new CombatResult
        {
            attacker    = attacker,
            defender    = defender,
            attackRoll  = attackRoll,
            defenseRoll = defenseRoll,
            attackerWon = attackerWon,
            tile        = tile
        });
    }

    PlayerData GetRival(PlayerData player)
    {
        return player == TurnManager.Instance.hero
            ? TurnManager.Instance.villain
            : TurnManager.Instance.hero;
    }
}
