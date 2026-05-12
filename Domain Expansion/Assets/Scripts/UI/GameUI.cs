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
    public TextMeshProUGUI turnTimerText;

    [Header("Dado (centro)")]
    public TextMeshProUGUI diceFaceText;
    public TextMeshProUGUI diceResultText;

    [Header("Botón de Construcción")]
    public UnityEngine.UI.Button btnBuild;

    [Header("Panel Elección Pre-Dado")]
    public GameObject actionChoicePanel;
    public UnityEngine.UI.Button btnAvanzar;
    public UnityEngine.UI.Button btnConsolidar;
    public UnityEngine.UI.Button btnPresionar;

    [Header("Botón Relanzar Dado")]
    public UnityEngine.UI.Button btnReroll;

    [Header("Botón Terminar Turno")]
    public UnityEngine.UI.Button btnEndTurn;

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

        if (btnAvanzar    != null) btnAvanzar.onClick.AddListener(() => TurnManager.Instance.HandleActionChoice(TurnManager.PreRollChoice.Advance));
        if (btnConsolidar != null) btnConsolidar.onClick.AddListener(() => TurnManager.Instance.HandleActionChoice(TurnManager.PreRollChoice.Consolidate));
        if (btnPresionar  != null) btnPresionar.onClick.AddListener(() => TurnManager.Instance.HandleActionChoice(TurnManager.PreRollChoice.PressOn));

        if (btnReroll != null)
        {
            btnReroll.onClick.AddListener(OnRerollClicked);
            btnReroll.gameObject.SetActive(false);
        }

        if (btnEndTurn != null)
        {
            btnEndTurn.onClick.AddListener(OnEndTurnClicked);
            btnEndTurn.gameObject.SetActive(false);
        }

        if (actionChoicePanel != null) actionChoicePanel.SetActive(false);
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

        // Ocultar el botón de reroll si el TurnManager ya lo invalidó
        if (btnReroll != null && btnReroll.gameObject.activeSelf && !TurnManager.Instance.canReroll)
            btnReroll.gameObject.SetActive(false);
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
        if (btnReroll      != null) btnReroll.gameObject.SetActive(false);
        if (btnEndTurn     != null) btnEndTurn.gameObject.SetActive(false);
        if (actionChoicePanel != null) actionChoicePanel.SetActive(false);
        BuildingUI.Instance?.CloseAll();
    }

    void OnPhaseChanged(TurnManager.TurnPhase phase)
    {
        gameStarted = true;

        if (phaseText != null)
        {
            phaseText.text = phase switch
            {
                TurnManager.TurnPhase.ActionChoice => "Elegí tu postura",
                TurnManager.TurnPhase.StartOfTurn  => "",
                TurnManager.TurnPhase.RollDice     => "Tirá el dado",
                TurnManager.TurnPhase.Action       => TurnManager.Instance.isConsolidating ? "Consolidando — hacé click en una casilla resaltada para construir" : "Elegí una casilla",
                TurnManager.TurnPhase.EndOfTurn    => "",
                _                                  => ""
            };
        }

        if (actionChoicePanel != null)
            actionChoicePanel.SetActive(phase == TurnManager.TurnPhase.ActionChoice);

        if (phase != TurnManager.TurnPhase.ActionChoice && TurnManager.Instance.currentPlayer != null)
        {
            RefreshTurnBanner(TurnManager.Instance.currentPlayer);
            RefreshActivePanel(TurnManager.Instance.currentPlayer);
        }

        if (phase != TurnManager.TurnPhase.Action && btnReroll != null)
            btnReroll.gameObject.SetActive(false);

        if (btnEndTurn != null)
            btnEndTurn.gameObject.SetActive(phase == TurnManager.TurnPhase.Action);
    }

    void OnDiceRolled(int result)
    {
        if (phaseText != null) phaseText.text = TurnManager.Instance.canReroll ? "Podes relanzar (2 DEs) o moverte" : "Moviendo...";
        StartCoroutine(AnimateDice(result));

        if (btnReroll != null)
            btnReroll.gameObject.SetActive(TurnManager.Instance.canReroll);
    }

    void OnRerollClicked()
    {
        TurnManager.Instance.RerollDice();
        if (btnReroll != null) btnReroll.gameObject.SetActive(false);
    }

    void OnEndTurnClicked()
    {
        TurnManager.Instance.EndTurn();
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
        if (TurnManager.Instance.isConsolidating)
        {
            BuildingUI.Instance?.ShowConsolidateMode(player);
            return;
        }
        PlayerToken token = (player == TurnManager.Instance.hero)
            ? TurnManager.Instance.heroToken
            : TurnManager.Instance.villainToken;
        BuildingUI.Instance?.ShowForTile(token.currentTile, player);
    }

    void UpdateBuildButton(TurnManager.TurnPhase phase)
    {
        if (btnBuild == null || TurnManager.Instance == null) return;

        var player = TurnManager.Instance.currentPlayer;

        // Consolidar: mostrar botón en Action si hay alguna casilla donde construir
        if (phase == TurnManager.TurnPhase.Action && TurnManager.Instance.isConsolidating)
        {
            bool canBuild = !TurnManager.Instance.blockBuildingThisTurn
                         && TurnManager.Instance.FirstRoundComplete
                         && HasAnyBuildableTile(player);
            btnBuild.gameObject.SetActive(canBuild);
            if (canBuild)
            {
                btnBuild.interactable = true;
                var img = btnBuild.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.color = new Color(0.15f, 0.50f, 0.85f);
                var tmp = btnBuild.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (tmp != null) { tmp.text = "Construir"; tmp.color = Color.white; }
            }
            return;
        }

        if (phase != TurnManager.TurnPhase.RollDice)
        {
            btnBuild.gameObject.SetActive(false);
            return;
        }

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

    bool HasAnyBuildableTile(PlayerData player)
    {
        foreach (Tile t in GridManager.Instance.grid)
        {
            if (t.owner != player.owner) continue;
            if (BuildingSystem.Instance.CanBuildAldea(t, player)) return true;
            if (BuildingSystem.Instance.CanUpgrade(t, player)) return true;
            if (t.type == Tile.TileType.Estrategica
                && (StrategicLocationManager.Instance?.GetLocation(t)?.CanUpgrade(player) ?? false)) return true;
        }
        return BuildingSystem.Instance.GetCities(player).Count > 0
            && player.currentDE >= BuildingSystem.EXPAND_COST;
    }
}
