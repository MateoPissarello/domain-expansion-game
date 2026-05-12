using UnityEngine;
using UnityEngine.Events;

public class DiceSystem : MonoBehaviour
{
    public static DiceSystem Instance { get; private set; }

    [Header("Configuraci�n")]
    public int diceFaces = 6;

    // Resultado del �ltimo lanzamiento
    public int lastRoll { get; private set; }
    public bool hasRolled { get; private set; } = false;

    public UnityEvent<int> onDiceRolled; // UI escucha esto

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Llamado por el jugador al inicio de su turno
    public int Roll()
    {
        lastRoll = Random.Range(1, diceFaces + 1);
        hasRolled = true;
        onDiceRolled?.Invoke(lastRoll);
        Debug.Log($"[Dado] Resultado: {lastRoll}");
        return lastRoll;
    }

    public void Reset()
    {
        hasRolled = false;
        lastRoll = 0;
    }

    // Roll sin efectos de estado — usado por CombatSystem
    public int RollForCombat() => Random.Range(1, diceFaces + 1);
}