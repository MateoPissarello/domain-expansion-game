using UnityEngine;
using UnityEngine.Events;

public class PlayerData : MonoBehaviour
{
    [Header("Identidad")]
    public string playerName = "Jugador";
    public Tile.TileOwner owner = Tile.TileOwner.None;

    public enum Role { Hero, Villain }
    public Role role = Role.Hero;

    [Header("Recursos")]
    public int currentDE = 0;
    public int currentPower = 0;
    public int totalDEsProduced { get; private set; }

    public UnityEvent<int> onDEChanged;
    public UnityEvent<int> onPowerChanged;

    // ── DEs ───────────────────────────────────────
    public void AddDE(int amount)
    {
        currentDE += amount;
        if (amount > 0) totalDEsProduced += amount;
        onDEChanged?.Invoke(currentDE);
        Debug.Log($"[{playerName}] +{amount} DEs → Total: {currentDE} (histórico: {totalDEsProduced})");
    }

    public bool SpendDE(int amount)
    {
        if (currentDE < amount)
        {
            Debug.LogWarning($"[{playerName}] No tiene suficientes DEs ({currentDE}/{amount})");
            return false;
        }
        currentDE -= amount;
        onDEChanged?.Invoke(currentDE);
        return true;
    }

    // ── Poder ─────────────────────────────────────
    public void AddPower(int amount)
    {
        currentPower += amount;
        onPowerChanged?.Invoke(currentPower);
        Debug.Log($"[{playerName}] +{amount} Poder → Total: {currentPower}");
    }

    // Excepción al "Poder solo sube": Fortaleza Mayor mejorada y ciertas cartas
    public void RemovePower(int amount)
    {
        currentPower = Mathf.Max(0, currentPower - amount);
        onPowerChanged?.Invoke(currentPower);
        Debug.Log($"[{playerName}] -{amount} Poder → Total: {currentPower}");
    }

    // ── Sistema Moral ─────────────────────────────
    public void ApplyMoralPenalty()
    {
        int penalty = 2;
        currentDE = Mathf.Max(0, currentDE - penalty);
        onDEChanged?.Invoke(currentDE);
        Debug.Log($"[{playerName}] Penalización moral: -{penalty} DEs");
    }
}
