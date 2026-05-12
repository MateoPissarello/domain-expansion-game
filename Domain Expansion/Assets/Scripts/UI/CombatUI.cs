using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class CombatUI : MonoBehaviour
{
    public static CombatUI Instance { get; private set; }

    [Header("Panel de Combate")]
    public GameObject combatPanel;
    public TextMeshProUGUI attackerText;
    public TextMeshProUGUI defenderText;
    public TextMeshProUGUI resultText;
    public Button btnContinue;

    [Header("Configuración")]
    public float autoDismissSeconds = 4f;

    private Coroutine autoDismissCoroutine;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (combatPanel != null) combatPanel.SetActive(false);
        if (btnContinue != null) btnContinue.onClick.AddListener(Hide);

        if (CombatSystem.Instance != null)
            CombatSystem.Instance.onCombatResolved.AddListener(ShowResult);
    }

    void ShowResult(CombatSystem.CombatResult r)
    {
        if (combatPanel == null) return;

        if (attackerText != null)
            attackerText.text = $"Ataque — {r.attacker.playerName}: <b>{r.attackRoll}</b>";

        if (defenderText != null)
            defenderText.text = $"Defensa — {r.defender.playerName}: <b>{r.defenseRoll}</b>";

        if (resultText != null)
        {
            if (r.attackerWon)
                resultText.text = $"<color=#FFD700>¡{r.attacker.playerName} conquista la casilla!</color>\n+2 DE · +1 Poder";
            else
                resultText.text = $"<color=#88AAFF>{r.defender.playerName} defiende su territorio.</color>";
        }

        combatPanel.SetActive(true);

        if (autoDismissCoroutine != null) StopCoroutine(autoDismissCoroutine);
        autoDismissCoroutine = StartCoroutine(AutoDismiss());
    }

    IEnumerator AutoDismiss()
    {
        yield return new WaitForSeconds(autoDismissSeconds);
        Hide();
    }

    void Hide()
    {
        if (autoDismissCoroutine != null) { StopCoroutine(autoDismissCoroutine); autoDismissCoroutine = null; }
        combatPanel?.SetActive(false);
    }
}
