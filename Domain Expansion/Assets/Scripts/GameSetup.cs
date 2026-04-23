using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameSetup : MonoBehaviour
{
    public static GameSetup Instance { get; private set; }

    [Header("Panel de configuración")]
    public GameObject setupPanel;
    public TMP_Dropdown durationDropdown;
    public TMP_InputField heroNameInput;      // Jugador 1
    public TMP_InputField villainNameInput;   // Jugador 2
    public Button startButton;
    public Button[] durationButtons;          // [0]=Corta, [1]=Normal, [2]=Larga
    public TextMeshProUGUI cornerResultText;  // resultado del dado, oculto hasta presionar start

    [Header("Paneles de juego (ocultos hasta iniciar)")]
    public GameObject[] gamePanels; // arrastra aquí: PanelHero, PanelVillain, TurnBanner, DiceButton, etc.

    [Header("Panel selección de esquina")]
    public GameObject cornerSelectionPanel;
    public TextMeshProUGUI cornerPromptText;
    public Button[] cornerButtons;            // [0]=InfIzq [1]=InfDer [2]=SupIzq [3]=SupDer

    // Duración: Corta=25%+30min | Normal=35%+sin límite | Larga=50%+sin límite
    private static readonly float[] goalFactors  = { 0.25f, 0.35f, 0.50f };
    private static readonly float[] timerSeconds = { 1800f,  0f,    0f   };

    private int   selectedDurationIdx = 1;
    private static readonly Color colorSelected   = new Color(0.15f, 0.55f, 0.15f);
    private static readonly Color colorUnselected = new Color(0.25f, 0.25f, 0.35f);

    // Estado entre fases
    private string pendingHeroName, pendingVillainName;
    private float  pendingGoalFactor, pendingTimer;
    private bool   pendingHeroGoesFirst;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {

        if (gamePanels != null)
            foreach (var panel in gamePanels)
                if (panel != null) panel.SetActive(false);

        if (setupPanel != null) setupPanel.SetActive(true);
        if (cornerSelectionPanel != null) cornerSelectionPanel.SetActive(false);
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);

        if (gamePanels != null)
        foreach (var panel in gamePanels)
            if (panel != null) panel.SetActive(false);


        if (durationButtons != null)
            for (int i = 0; i < durationButtons.Length; i++)
            {
                int captured = i;
                durationButtons[i].onClick.AddListener(() => SetDuration(captured));
            }

        if (cornerButtons != null)
            for (int i = 0; i < cornerButtons.Length; i++)
            {
                int captured = i;
                cornerButtons[i].onClick.AddListener(() => OnCornerSelected(captured));
            }

        SetDuration(selectedDurationIdx);
    }

    public void SetDuration(int idx)
    {
        selectedDurationIdx = Mathf.Clamp(idx, 0, 2);
        if (durationButtons == null) return;
        for (int i = 0; i < durationButtons.Length; i++)
        {
            var img = durationButtons[i].GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = i == selectedDurationIdx ? colorSelected : colorUnselected;
        }
    }

    // ── Fase 1: configuración ─────────────────────────────────────────────────

    void OnStartClicked()
    {
        int idx = durationDropdown != null ? Mathf.Clamp(durationDropdown.value, 0, 2) : selectedDurationIdx;
        pendingGoalFactor = goalFactors[idx];
        pendingTimer      = timerSeconds[idx];

        string name1 = heroNameInput   != null && heroNameInput.text.Trim().Length   > 0 ? heroNameInput.text.Trim()   : "Jugador 1";
        string name2 = villainNameInput != null && villainNameInput.text.Trim().Length > 0 ? villainNameInput.text.Trim() : "Jugador 2";

        // Asignación aleatoria de roles
        bool p1IsHero = Random.value >= 0.5f;
        pendingHeroName    = p1IsHero ? name1 : name2;
        pendingVillainName = p1IsHero ? name2 : name1;

        // Dado de inicio
        int roll1, roll2;
        do { roll1 = DiceSystem.Instance.RollForCombat(); roll2 = DiceSystem.Instance.RollForCombat(); }
        while (roll1 == roll2);

        bool roll1Wins         = roll1 > roll2;
        string winnerName      = roll1Wins ? name1 : name2;
        string winnerRole      = (roll1Wins == p1IsHero) ? "Héroe" : "Villano";
        // El ganador del dado elige esquina Y empieza el turno
        pendingHeroGoesFirst   = (p1IsHero && roll1Wins) || (!p1IsHero && !roll1Wins);

        string r1Label = p1IsHero ? "Héroe" : "Villano";
        string r2Label = p1IsHero ? "Villano" : "Héroe";

        if (cornerPromptText != null)
            cornerPromptText.text =
                $"Roles asignados: <b>{name1}</b> → {r1Label} | <b>{name2}</b> → {r2Label}\n\n" +
                $"Dados de inicio: {name1} [{roll1}] vs {name2} [{roll2}]\n" +
                $"<b>{winnerName} ({winnerRole})</b> elige su esquina de inicio:";

        if (setupPanel != null) setupPanel.SetActive(false);
        if (cornerSelectionPanel != null) cornerSelectionPanel.SetActive(true);
    }

    // ── Fase 2: selección de esquina ──────────────────────────────────────────

    void OnCornerSelected(int cornerIdx)
    {

        if (gamePanels != null)
            foreach (var panel in gamePanels)
                if (panel != null) panel.SetActive(true);

        TurnManager.Instance.Configure(pendingHeroName, pendingVillainName, pendingGoalFactor);
        VictorySystem.Instance?.StartTimer(pendingTimer);

        if (cornerSelectionPanel != null) cornerSelectionPanel.SetActive(false);
        TurnManager.Instance.StartGame(cornerIdx, pendingHeroGoesFirst);
    }
}
