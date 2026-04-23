using UnityEngine;
using TMPro;
using System.Collections;

public class GameUI : MonoBehaviour
{
    [Header("Panel Héroe (izquierda)")]
    public TextMeshProUGUI heroName;
    public TextMeshProUGUI heroDE;
    public TextMeshProUGUI heroPower;

    [Header("Panel Villano (derecha)")]
    public TextMeshProUGUI villainName;
    public TextMeshProUGUI villainDE;
    public TextMeshProUGUI villainPower;

    [Header("Banner de Turno (centro-top)")]
    public TextMeshProUGUI turnText;
    public TextMeshProUGUI phaseText;
    public TextMeshProUGUI powerGoalText;
    public TextMeshProUGUI turnTimerText;   // cuenta regresiva de 60s

    [Header("Dado (centro)")]
    public TextMeshProUGUI diceFaceText;    // número grande animado
    public TextMeshProUGUI diceResultText;  // "Nombre sacó N"

    [Header("Botón de Construcción")]
    public UnityEngine.UI.Button btnBuild;

    private static readonly Color colorHero    = new Color(1f,  0.85f, 0.2f);
    private static readonly Color colorVillain = new Color(0.5f, 0.5f, 1f);
    private static readonly Color colorActive   = Color.white;
    private static readonly Color colorInactive = new Color(0.5f, 0.5f, 0.5f);

    private PlayerData hero;
    private PlayerData villain;
    private bool gameStarted = false;

    void Start()
    {
        if (TurnManager.Instance == null) return;
        hero    = TurnManager.Instance.hero;
        villain = TurnManager.Instance.villain;

        hero.onDEChanged.AddListener(_ => RefreshHero());
        hero.onPowerChanged.AddListener(_ => RefreshHero());
        villain.onDEChanged.AddListener(_ => RefreshVillain());
        villain.onPowerChanged.AddListener(_ => RefreshVillain());

        TurnManager.Instance.onTurnChanged.AddListener(OnTurnChanged);
        TurnManager.Instance.onPhaseChanged.AddListener(OnPhaseChanged);
        TurnManager.Instance.onDiceRolled.AddListener(OnDiceRolled);
        TurnManager.Instance.onPhaseChanged.AddListener(UpdateBuildButton);
        TurnManager.Instance.onTurnChanged.AddListener(_ => UpdateBuildButton(TurnManager.Instance.currentPhase));

        if (btnBuild != null)
        {
            btnBuild.onClick.AddListener(OnBuildClicked);
            btnBuild.gameObject.SetActive(false);
        }

        if (diceFaceText  != null) diceFaceText.text  = "";
        if (diceResultText != null) diceResultText.text = "";
        if (turnTimerText  != null) turnTimerText.gameObject.SetActive(false);
        if (phaseText      != null) phaseText.text = "";
        if (turnText       != null) turnText.text  = "";

        RefreshHero();
        RefreshVillain();
    }

    void Update()
    {
        if (!gameStarted) return;

        // Mostrar cuenta regresiva de turno si está activa
        float remaining = TurnManager.Instance.TurnTimeRemaining;
        if (turnTimerText != null)
        {
            bool active = remaining > 0f;
            if (turnTimerText.gameObject.activeSelf != active)
                turnTimerText.gameObject.SetActive(active);
            if (active)
            {
                turnTimerText.text  = $"Fin de turno en {Mathf.CeilToInt(remaining)}s";
                turnTimerText.color = remaining <= 10f ? Color.red : Color.white;
            }
        }
    }

    // ── Eventos ──────────────────────────────────────────────────────────────

    void OnTurnChanged(PlayerData current)
    {
        gameStarted = true;
        RefreshTurnBanner(current);
        RefreshActivePanel(current);
        RefreshPowerGoal();
        if (diceFaceText   != null) diceFaceText.text   = "";
        if (diceResultText != null) diceResultText.text = "";
        if (phaseText      != null) phaseText.text      = "";
    }

    void OnPhaseChanged(TurnManager.TurnPhase phase)
    {
        gameStarted = true;
        if (phaseText == null) return;
        phaseText.text = phase switch
        {
            TurnManager.TurnPhase.StartOfTurn => "",
            TurnManager.TurnPhase.RollDice    => "Tirá el dado",
            TurnManager.TurnPhase.Action      => "Elegí una casilla",
            TurnManager.TurnPhase.EndOfTurn   => "",
            _                                 => ""
        };

        // Refresh banner al inicio de la primera fase (el juego acaba de empezar)
        if (TurnManager.Instance.currentPlayer != null)
        {
            RefreshTurnBanner(TurnManager.Instance.currentPlayer);
            RefreshActivePanel(TurnManager.Instance.currentPlayer);
        }
    }

    void OnDiceRolled(int result)
    {
        if (phaseText != null) phaseText.text = "Moviendo...";
        StartCoroutine(AnimateDice(result));
    }

    IEnumerator AnimateDice(int finalResult)
    {
        int maxFaces = DiceSystem.Instance != null ? DiceSystem.Instance.diceFaces : 12;
        float duration = 0.7f;
        float interval = 0.06f;
        float elapsed  = 0f;

        while (elapsed < duration)
        {
            int fake = Random.Range(1, maxFaces + 1);
            if (diceFaceText != null) diceFaceText.text = fake.ToString();
            elapsed += interval;
            yield return new WaitForSeconds(interval);
        }

        if (diceFaceText != null) diceFaceText.text = finalResult.ToString();

        string name = TurnManager.Instance?.currentPlayer?.playerName ?? "Jugador";
        if (diceResultText != null)
            diceResultText.text = $"{name} sacó {finalResult}";
    }

    // ── Refresh helpers ───────────────────────────────────────────────────────

    void RefreshHero()
    {
        int goal = TurnManager.Instance != null ? TurnManager.Instance.powerGoal : 0;
        bool isHero = hero.role == PlayerData.Role.Hero;
        string roleLabel = isHero ? "Héroe" : "Villano";

        if (heroName  != null) heroName.text  = $"{hero.playerName}\n<size=14><color=#888888>({roleLabel})</color></size>";
        if (heroDE    != null) heroDE.text    = $"DEs: {hero.currentDE}";
        if (heroPower != null) heroPower.text = goal > 0
            ? $"Poder: {hero.currentPower} / {goal}"
            : $"Poder: {hero.currentPower}";
    }

    void RefreshVillain()
    {
        int goal = TurnManager.Instance != null ? TurnManager.Instance.powerGoal : 0;
        bool isVillain = villain.role == PlayerData.Role.Villain;
        string roleLabel = isVillain ? "Villano" : "Héroe";

        if (villainName  != null) villainName.text  = $"{villain.playerName}\n<size=14><color=#888888>({roleLabel})</color></size>";
        if (villainDE    != null) villainDE.text    = $"DEs: {villain.currentDE}";
        if (villainPower != null) villainPower.text = goal > 0
            ? $"Poder: {villain.currentPower} / {goal}"
            : $"Poder: {villain.currentPower}";
    }

    void RefreshPowerGoal()
    {
        if (powerGoalText != null && TurnManager.Instance != null)
            powerGoalText.text = $"Meta: {TurnManager.Instance.powerGoal} Poder";
    }

    void RefreshTurnBanner(PlayerData current)
    {
        if (current == null || turnText == null) return;
        bool isHero  = current.role == PlayerData.Role.Hero;
        string role  = isHero ? "Héroe" : "Villano";
        int turn = TurnManager.Instance != null ? TurnManager.Instance.turnNumber : 1;
        turnText.text  = $"Turno {turn} — {current.playerName} ({role})";
        turnText.color = isHero ? colorHero : colorVillain;
    }

    void RefreshActivePanel(PlayerData current)
    {
        if (current == null) return;
        bool heroActive = current.role == PlayerData.Role.Hero;

        SetColor(heroName,    heroActive ? colorActive : colorInactive);
        SetColor(heroDE,      heroActive ? colorActive : colorInactive);
        SetColor(heroPower,   heroActive ? colorActive : colorInactive);

        SetColor(villainName,  !heroActive ? colorActive : colorInactive);
        SetColor(villainDE,    !heroActive ? colorActive : colorInactive);
        SetColor(villainPower, !heroActive ? colorActive : colorInactive);
    }

    void SetColor(TextMeshProUGUI t, Color c) { if (t != null) t.color = c; }

    // ── Botón Construir ───────────────────────────────────────────────────────

    void OnBuildClicked()
    {
        var player = TurnManager.Instance.currentPlayer;
        PlayerToken token = (player == TurnManager.Instance.hero)
            ? TurnManager.Instance.heroToken
            : TurnManager.Instance.villainToken;
        BuildingUI.Instance?.ShowForTile(token.currentTile, player);
    }

    void UpdateBuildButton(TurnManager.TurnPhase phase)
    {
        if (btnBuild == null || TurnManager.Instance == null) return;

        if (phase != TurnManager.TurnPhase.RollDice)
        {
            btnBuild.gameObject.SetActive(false);
            return;
        }

        var player = TurnManager.Instance.currentPlayer;
        PlayerToken token = (player == TurnManager.Instance.hero)
            ? TurnManager.Instance.heroToken
            : TurnManager.Instance.villainToken;
        Tile tile = token?.currentTile;

        bool onOwnTile = tile != null
            && tile.owner == player.owner
            && TurnManager.Instance.FirstRoundComplete
            && !TurnManager.Instance.blockBuildingThisTurn;

        btnBuild.gameObject.SetActive(onOwnTile);

        if (onOwnTile)
        {
            bool canAct = BuildingSystem.Instance.CanBuildAldea(tile, player)
                       || BuildingSystem.Instance.CanUpgrade(tile, player)
                       || (tile.type == Tile.TileType.Estrategica
                           && (StrategicLocationManager.Instance?.GetLocation(tile)?.CanUpgrade(player) ?? false))
                       || (BuildingSystem.Instance.GetCities(player).Count > 0
                           && player.currentDE >= BuildingSystem.EXPAND_COST);
            btnBuild.interactable = canAct;

            var img = btnBuild.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
                img.color = canAct ? new Color(0.15f, 0.50f, 0.85f) : new Color(0.25f, 0.25f, 0.25f, 0.55f);
            var tmp = btnBuild.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tmp != null)
                tmp.color = canAct ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.8f);
        }
    }
}
