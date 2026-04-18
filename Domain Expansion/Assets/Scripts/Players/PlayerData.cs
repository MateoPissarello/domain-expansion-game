using UnityEngine;
using UnityEngine.Events;

public class PlayerData : MonoBehaviour
{
    [Header("Identidad")]
    public string playerName = "Jugador";
    public Tile.TileOwner owner = Tile.TileOwner.None;

    public enum Role { Hero, Villain }
    public Role role = Role.Hero;

    [Header("Stats")]
    public int maxHP = 10;
    public int currentHP;
    public int currentDE = 0;

    public int attackPower = 3;
    public int defensePower = 2;

    // Eventos
    public UnityEvent<int> onDEChanged;
    public UnityEvent<int> onHPChanged;

    void Awake()
    {
        currentHP = maxHP;
    }

    // ── DEs ───────────────────────────────────────
    public void AddDE(int amount)
    {
        currentDE += amount;
        onDEChanged?.Invoke(currentDE);
        Debug.Log($"[{playerName}] +{amount} DEs → Total: {currentDE}");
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

    // ── Vida ──────────────────────────────────────
    public void TakeDamage(int amount)
    {
        currentHP = Mathf.Max(0, currentHP - amount);
        onHPChanged?.Invoke(currentHP);
        Debug.Log($"[{playerName}] -{amount} HP → HP restante: {currentHP}");
    }

    public void Heal(int amount)
    {
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        onHPChanged?.Invoke(currentHP);
    }

    // ── Sistema Moral ─────────────────────────────
    // Penalización si actúa diferente a su rol
    public void ApplyMoralPenalty()
    {
        int penalty = 2;
        currentDE = Mathf.Max(0, currentDE - penalty);
        onDEChanged?.Invoke(currentDE);
        Debug.Log($"[{playerName}] Penalización moral: -{penalty} DEs");
    }

    public bool IsAlive() => currentHP > 0;
}