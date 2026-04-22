using UnityEngine;
using UnityEngine.Events;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    [Header("Jugadores")]
    public PlayerData hero;
    public PlayerData villain;

    [Header("Tokens")]
    public PlayerToken heroToken;
    public PlayerToken villainToken;

    public PlayerData currentPlayer { get; private set; }
    public int turnNumber { get; private set; } = 1;

    public enum TurnPhase { StartOfTurn, RollDice, Action, EndOfTurn }
    public TurnPhase currentPhase { get; private set; }

    public enum PlayerAction { None, Move, Build, Attack }
    public PlayerAction pendingAction { get; private set; } = PlayerAction.None;
    public bool actionUsed { get; private set; } = false;

    public UnityEvent<PlayerData> onTurnChanged;
    public UnityEvent<TurnPhase> onPhaseChanged;
    public UnityEvent<int> onTurnNumber;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (hero == null || villain == null)
        {
            Debug.LogError("[TurnManager] Asigna Hero y Villain en el Inspector.");
            return;
        }
        StartGame();
    }

    void StartGame()
    {
        turnNumber = 1;
        currentPlayer = hero;

        Tile heroStart = GridManager.Instance.GetTile(0, 0);
        Tile villainStart = GridManager.Instance.GetTile(
            GridManager.Instance.columns - 1,
            GridManager.Instance.rows - 1
        );

        heroToken.PlaceOnTile(heroStart);
        villainToken.PlaceOnTile(villainStart);

        Debug.Log("[TurnManager] ¡Partida iniciada! Turno del Héroe.");
        EnterPhase(TurnPhase.StartOfTurn);
    }

    void EnterPhase(TurnPhase phase)
    {
        currentPhase = phase;
        onPhaseChanged?.Invoke(phase);

        Debug.Log($"[TurnManager] Turno {turnNumber} — {currentPlayer.playerName} — Fase: {phase}");

        switch (phase)
        {
            case TurnPhase.StartOfTurn: HandleStartOfTurn(); break;
            case TurnPhase.RollDice:
                Debug.Log($"[TurnManager] {currentPlayer.playerName} debe lanzar el dado.");
                break;
            case TurnPhase.Action:
                actionUsed = false;
                pendingAction = PlayerAction.None;
                break;
            case TurnPhase.EndOfTurn: HandleEndOfTurn(); break;
        }
    }

    void HandleStartOfTurn()
    {
        if (DiceSystem.Instance == null)
        {
            Debug.LogError("[TurnManager] DiceSystem no encontrado.");
            return;
        }

        int tilesOwned = GridManager.Instance.CountTilesOwnedBy(currentPlayer.owner);
        int deGenerated = tilesOwned;
        currentPlayer.AddDE(deGenerated);

        Debug.Log($"[TurnManager] {currentPlayer.playerName} generó {deGenerated} DEs. Total: {currentPlayer.currentDE}");

        DiceSystem.Instance.Reset();
        EnterPhase(TurnPhase.RollDice);
    }

    void HandleEndOfTurn()
    {
        if (CheckVictory()) return;

        currentPlayer = (currentPlayer == hero) ? villain : hero;
        if (currentPlayer == hero) turnNumber++;

        onTurnChanged?.Invoke(currentPlayer);
        onTurnNumber?.Invoke(turnNumber);

        Debug.Log($"[TurnManager] Ahora juega: {currentPlayer.playerName}");
        EnterPhase(TurnPhase.StartOfTurn);
    }

    public void RollDiceAndMove()
    {
        Debug.Log($"[Dado] Botón presionado. Fase actual: {currentPhase}");

        if (currentPhase != TurnPhase.RollDice)
        {
            Debug.LogWarning("[Dado] BLOQUEADO: no es fase RollDice.");
            return;
        }

        if (DiceSystem.Instance == null)
        {
            Debug.LogError("[Dado] BLOQUEADO: DiceSystem.Instance es null.");
            return;
        }

        int result = DiceSystem.Instance.Roll();
        Debug.Log($"[Dado] Resultado: {result}");

        EnterPhase(TurnPhase.Action);

        PlayerToken activeToken = (currentPlayer == hero) ? heroToken : villainToken;
        Debug.Log($"[Dado] Token activo: {activeToken?.name ?? "NULL"}");
        activeToken.ShowReachableTiles(result);
    }

    public void SelectAction(PlayerAction action)
    {
        if (currentPhase != TurnPhase.Action) { Debug.LogWarning("[TurnManager] No es fase de acción."); return; }
        if (actionUsed) { Debug.LogWarning("[TurnManager] Ya usaste tu acción."); return; }
        pendingAction = action;
    }

    public void ConfirmActionUsed()
    {
        actionUsed = true;
        pendingAction = PlayerAction.None;
    }

    public void EndTurn()
    {
        if (currentPhase != TurnPhase.Action) { Debug.LogWarning("[TurnManager] Solo puedes terminar en fase Action."); return; }
        PlayerToken.ClearSelection();
        Debug.Log($"[TurnManager] {currentPlayer.playerName} terminó su turno.");
        EnterPhase(TurnPhase.EndOfTurn);
    }

    bool CheckVictory()
    {
        int totalTiles = GridManager.Instance.columns * GridManager.Instance.rows;
        int owned = GridManager.Instance.CountTilesOwnedBy(currentPlayer.owner);
        if (owned >= totalTiles)
        {
            Debug.Log($"[TurnManager] ¡{currentPlayer.playerName} domina el mapa!");
            return true;
        }

        PlayerData rival = (currentPlayer == hero) ? villain : hero;
        if (rival.currentHP <= 0)
        {
            Debug.Log($"[TurnManager] ¡{rival.playerName} fue eliminado!");
            return true;
        }

        return false;
    }

    public bool IsCurrentPlayer(PlayerData player) => player == currentPlayer;
    public bool IsActionPhase() => currentPhase == TurnPhase.Action;
    public bool CanAct() => IsActionPhase() && !actionUsed;
}