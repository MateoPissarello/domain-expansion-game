using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardUI : MonoBehaviour
{
    public static CardUI Instance { get; private set; }

    public bool IsBlocking => (cardPickPanel != null && cardPickPanel.activeSelf)
                           || (cardPanel != null && cardPanel.activeSelf)
                           || (midMovePanel != null && midMovePanel.activeSelf);

    [Header("Panel Selección de Carta (boca abajo)")]
    public GameObject cardPickPanel;
    public Button btnCardLeft;
    public Button btnCardRight;

    [Header("Panel de Carta (Dilema / Evento)")]
    public GameObject cardPanel;
    public TextMeshProUGUI cardTitleText;
    public TextMeshProUGUI cardBodyText;
    public TextMeshProUGUI coherenceHintText;

    [Header("Botones del Panel de Carta")]
    public Button btnHeroic;
    public Button btnVillainous;
    public Button btnConfirm;

    [Header("Panel Pausa de Movimiento")]
    public GameObject midMovePanel;
    public TextMeshProUGUI midMoveText;
    public Button btnStayHere;
    public Button btnContinueMove;

    private System.Action pendingOnStay;
    private System.Action pendingOnContinue;
    private CardSystem.DilemmaCard pendingDilemmaCard;
    private PlayerData pendingDilemmaPlayer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (cardPickPanel != null) cardPickPanel.SetActive(false);
        if (cardPanel    != null) cardPanel.SetActive(false);
        if (midMovePanel != null) midMovePanel.SetActive(false);

        if (CardSystem.Instance != null)
        {
            CardSystem.Instance.hasUIListener = true;
            CardSystem.Instance.onDilemmaDrawn.AddListener(ShowDilemma);
            CardSystem.Instance.onEventDrawn.AddListener(ShowEvent);
        }

        if (btnCardLeft    != null) btnCardLeft.onClick.AddListener(OnCardPicked);
        if (btnCardRight   != null) btnCardRight.onClick.AddListener(OnCardPicked);
        if (btnHeroic      != null) btnHeroic.onClick.AddListener(OnChoiceHeroic);
        if (btnVillainous  != null) btnVillainous.onClick.AddListener(OnChoiceVillainous);
        if (btnConfirm     != null) btnConfirm.onClick.AddListener(OnConfirmEvent);
        if (btnStayHere    != null) btnStayHere.onClick.AddListener(OnStayHere);
        if (btnContinueMove != null) btnContinueMove.onClick.AddListener(OnContinueMoving);
    }

    // ── Dilema ────────────────────────────────────────────────────────────────

    void ShowDilemma(CardSystem.DilemmaCard card, PlayerData player)
    {
        // Paso 1: mostrar las dos cartas boca abajo para que el jugador elija una
        pendingDilemmaCard   = card;
        pendingDilemmaPlayer = player;
        cardPickPanel?.SetActive(true);
    }

    void OnCardPicked()
    {
        // El jugador eligió una carta (la revelamos)
        cardPickPanel?.SetActive(false);
        ShowDilemmaChoice(pendingDilemmaCard, pendingDilemmaPlayer);
    }

    void ShowDilemmaChoice(CardSystem.DilemmaCard card, PlayerData player)
    {
        if (cardPanel == null || card == null) return;

        if (cardTitleText != null) cardTitleText.text = card.title;
        if (cardBodyText  != null) cardBodyText.text  = "Tomá una decisión:";

        SetButtonLabel(btnHeroic,    $"A) {card.heroicText}");
        SetButtonLabel(btnVillainous, $"B) {card.villainousText}");

        bool isHero = player.role == PlayerData.Role.Hero;
        if (coherenceHintText != null)
            coherenceHintText.text = isHero
                ? "Héroe: la opción A es coherente con tu rol (+1 Poder bonus)."
                : "Villano: la opción B es coherente con tu rol (+1 Poder bonus).";

        SetActive(btnHeroic?.gameObject,    true);
        SetActive(btnVillainous?.gameObject, true);
        SetActive(btnConfirm?.gameObject,   false);

        cardPanel.SetActive(true);
    }

    void OnChoiceHeroic()
    {
        cardPanel.SetActive(false);
        CardSystem.Instance?.ResolveDilemma(CardSystem.DilemmaChoice.Heroic);
    }

    void OnChoiceVillainous()
    {
        cardPanel.SetActive(false);
        CardSystem.Instance?.ResolveDilemma(CardSystem.DilemmaChoice.Villainous);
    }

    // ── Evento ────────────────────────────────────────────────────────────────

    void ShowEvent(CardSystem.EventCard card)
    {
        if (cardPanel == null) return;

        if (cardTitleText    != null) cardTitleText.text    = card.title;
        if (cardBodyText     != null) cardBodyText.text     = card.description;
        if (coherenceHintText != null)
            coherenceHintText.text = card.affectsBoth
                ? "Afecta a ambos jugadores."
                : "Solo te afecta a vos.";

        SetActive(btnHeroic?.gameObject,    false);
        SetActive(btnVillainous?.gameObject, false);
        SetActive(btnConfirm?.gameObject,   true);

        cardPanel.SetActive(true);
    }

    void OnConfirmEvent() => cardPanel?.SetActive(false);

    // ── Mid-move popup ────────────────────────────────────────────────────────

    public void ShowMidMovePopup(Tile tile, System.Action onStay, System.Action onContinue)
    {
        pendingOnStay     = onStay;
        pendingOnContinue = onContinue;

        string typeName = tile.type switch
        {
            Tile.TileType.DilemaMoral => "Dilema Moral",
            Tile.TileType.EventoMundo => "Evento de Mundo",
            Tile.TileType.Estrategica => "Ubicación Estratégica",
            _                         => "Casilla especial"
        };

        if (midMoveText != null)
            midMoveText.text = $"<b>{typeName}</b>\n¿Querés quedarte aquí y resolver la casilla?";

        midMovePanel?.SetActive(true);
    }

    void OnStayHere()
    {
        midMovePanel?.SetActive(false);
        var cb = pendingOnStay;
        pendingOnStay     = null;
        pendingOnContinue = null;
        cb?.Invoke();
    }

    void OnContinueMoving()
    {
        midMovePanel?.SetActive(false);
        var cb = pendingOnContinue;
        pendingOnStay     = null;
        pendingOnContinue = null;
        cb?.Invoke();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static void SetActive(GameObject go, bool active) { if (go != null) go.SetActive(active); }

    static void SetButtonLabel(Button btn, string text)
    {
        if (btn == null) return;
        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null) tmp.text = text;
    }
}
