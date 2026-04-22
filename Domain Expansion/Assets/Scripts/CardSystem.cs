using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class CardSystem : MonoBehaviour
{
    public static CardSystem Instance { get; private set; }

    // UI se suscribe para mostrar la carta antes de resolver
    public UnityEvent<DilemmaCard, PlayerData> onDilemmaDrawn;
    public UnityEvent<EventCard> onEventDrawn;

    // ── Tipos de carta ────────────────────────────

    public enum DilemmaChoice { Heroic, Villainous }

    public class DilemmaCard
    {
        public string title;
        public string heroicText;
        public string villainousText;
        // Consecuencias según elección y rol
        public System.Action<PlayerData, PlayerData> heroicEffect;    // (active, rival)
        public System.Action<PlayerData, PlayerData> villainousEffect;
    }

    public class EventCard
    {
        public string title;
        public bool affectsBoth; // true = ambos jugadores, false = solo activo
        public System.Action<PlayerData, PlayerData> effect; // (active, rival)
    }

    // ── Mazos ─────────────────────────────────────
    private List<DilemmaCard> dilemmaDeck   = new();
    private List<DilemmaCard> dilemmaDiscard = new();
    private List<EventCard>   eventDeck     = new();
    private List<EventCard>   eventDiscard  = new();

    // Carta de dilema activa esperando resolución
    private DilemmaCard pendingDilemma;
    private PlayerData  pendingPlayer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        BuildDilemmaCards();
        BuildEventCards();
        Shuffle(dilemmaDeck);
        Shuffle(eventDeck);
        Debug.Log($"[CardSystem] Mazos listos: {dilemmaDeck.Count} dilemas, {eventDeck.Count} eventos.");
    }

    // ── API pública ───────────────────────────────

    // Llamado por TileResolver al caer en casilla Dilema Moral
    public void DrawMoralDilemma(PlayerData player)
    {
        if (dilemmaDeck.Count == 0) RefillDilemmaDeck();
        var card = dilemmaDeck[0];
        dilemmaDeck.RemoveAt(0);

        pendingDilemma = card;
        pendingPlayer  = player;

        Debug.Log($"[CardSystem] Dilema: \"{card.title}\" — A) {card.heroicText} | B) {card.villainousText}");
        onDilemmaDrawn?.Invoke(card, player);
        // Si no hay UI conectada, auto-resuelve con la opción coherente al rol
        if (onDilemmaDrawn == null || onDilemmaDrawn.GetPersistentEventCount() == 0)
            ResolveDilemma(player.role == PlayerData.Role.Hero ? DilemmaChoice.Heroic : DilemmaChoice.Villainous);
    }

    // Llamado por la UI cuando el jugador elige
    public void ResolveDilemma(DilemmaChoice choice)
    {
        if (pendingDilemma == null) return;

        var card   = pendingDilemma;
        var player = pendingPlayer;
        var rival  = GetRival(player);

        bool coherent = (player.role == PlayerData.Role.Hero && choice == DilemmaChoice.Heroic)
                     || (player.role == PlayerData.Role.Villain && choice == DilemmaChoice.Villainous);

        if (choice == DilemmaChoice.Heroic)
            card.heroicEffect?.Invoke(player, rival);
        else
            card.villainousEffect?.Invoke(player, rival);

        if (coherent)
        {
            player.AddPower(1);
            Debug.Log($"[CardSystem] Decisión coherente con el rol → +1 Poder bonus");
        }
        else
        {
            player.ApplyMoralPenalty();
            Debug.Log($"[CardSystem] Decisión contraria al rol → -2 DEs");
        }

        dilemmaDiscard.Add(card);
        pendingDilemma = null;
        pendingPlayer  = null;
    }

    // Llamado por TileResolver al caer en casilla Evento de Mundo
    public void DrawWorldEvent()
    {
        if (eventDeck.Count == 0) RefillEventDeck();
        var card = eventDeck[0];
        eventDeck.RemoveAt(0);

        var active = TurnManager.Instance.currentPlayer;
        var rival  = GetRival(active);

        Debug.Log($"[CardSystem] Evento: \"{card.title}\" (afecta {(card.affectsBoth ? "a ambos" : "solo al activo")})");
        onEventDrawn?.Invoke(card);
        card.effect?.Invoke(active, rival);

        eventDiscard.Add(card);
    }

    // ── Construcción de mazos ─────────────────────

    void BuildDilemmaCards()
    {
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Aldea Vulnerable",
            heroicText   = "Gastas 2 DEs, ganas 2 Poder",
            villainousText = "Ganas 4 DEs, 0 Poder",
            heroicEffect   = (p, r) => { if (p.SpendDE(2)) p.AddPower(2); },
            villainousEffect = (p, r) => p.AddDE(4)
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Espía Capturado",
            heroicText   = "Ganas 1 Poder, rival pierde 2 DEs",
            villainousText = "Ganas 4 DEs, rival pierde 1 DE",
            heroicEffect   = (p, r) => { p.AddPower(1); r.SpendDE(2); },
            villainousEffect = (p, r) => { p.AddDE(4); r.SpendDE(1); }
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Mina Profunda",
            heroicText   = "Ambos ganan 2 DEs, tú ganas 1 Poder",
            villainousText = "Ganas 5 DEs, rival pierde 2 DEs",
            heroicEffect   = (p, r) => { p.AddDE(2); p.AddPower(1); r.AddDE(2); },
            villainousEffect = (p, r) => { p.AddDE(5); r.SpendDE(2); }
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Mercado Oscuro",
            heroicText   = "Ganas 1 Poder",
            villainousText = "Ganas 6 DEs, pierdes 2 Poder",
            heroicEffect   = (p, r) => p.AddPower(1),
            villainousEffect = (p, r) => { p.AddDE(6); p.RemovePower(2); }
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Rebelión Interna",
            heroicText   = "Gastas 3 DEs, ganas 3 Poder",
            villainousText = "Ganas 2 DEs, pierdes 1 casilla aleatoria",
            heroicEffect   = (p, r) => { if (p.SpendDE(3)) p.AddPower(3); },
            villainousEffect = (p, r) => { p.AddDE(2); LoseRandomTile(p); }
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Reliquia Antigua",
            heroicText   = "Ganas 2 Poder",
            villainousText = "Ganas 5 DEs, 0 Poder",
            heroicEffect   = (p, r) => p.AddPower(2),
            villainousEffect = (p, r) => p.AddDE(5)
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Bosque Sagrado",
            heroicText   = "Ganas 3 Poder, +1 DE/turno por 2 turnos",
            villainousText = "Ganas 4 DEs inmediatamente",
            heroicEffect   = (p, r) => { p.AddPower(3); p.AddDE(2); }, // simplificado: 2 DEs ahora
            villainousEffect = (p, r) => p.AddDE(4)
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Fortaleza Débil",
            heroicText   = "Gastas 2 DEs, +2 al dado en próximo combate",
            villainousText = "Rival puede reclamarla sin combate, tú ganas 3 DEs",
            heroicEffect   = (p, r) => { if (p.SpendDE(2)) p.AddDE(2); }, // placeholder: devuelve los DEs como bonus
            villainousEffect = (p, r) => { LoseRandomTile(p); p.AddDE(3); }
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Crisis Humanitaria",
            heroicText   = "Gastas 4 DEs, ganas 4 Poder (y recuperas los DEs)",
            villainousText = "Ganas 3 DEs, rival pierde 2 DEs",
            heroicEffect   = (p, r) => { if (p.SpendDE(4)) { p.AddPower(4); p.AddDE(4); } },
            villainousEffect = (p, r) => { p.AddDE(3); r.SpendDE(2); }
        });
        dilemmaDeck.Add(new DilemmaCard
        {
            title        = "Conflicto Territorial",
            heroicText   = "Ganas 2 Poder, ambos ganan 1 DE",
            villainousText = "Ganas 3 DEs y 1 Poder, rival pierde 1 Poder",
            heroicEffect   = (p, r) => { p.AddPower(2); p.AddDE(1); r.AddDE(1); },
            villainousEffect = (p, r) => { p.AddDE(3); p.AddPower(1); r.RemovePower(1); }
        });
    }

    void BuildEventCards()
    {
        // Solo activo
        AddEvent("Hallazgo Inesperado",   false, (p, r) => p.AddDE(4));
        AddEvent("Refuerzos Misteriosos", false, (p, r) => p.AddPower(2));
        AddEvent("Viento a Favor",        false, (p, r) => { /* TODO: +3 pasos extra este turno */ Debug.Log("[CardSystem] Viento a Favor: pendiente integración con PlayerToken"); });
        AddEvent("Inspiración Repentina", false, (p, r) => { /* TODO: próxima construcción -2 DEs */ Debug.Log("[CardSystem] Inspiración Repentina: pendiente BuildingSystem"); });
        AddEvent("Golpe de Suerte",       false, (p, r) => { /* TODO: mover distancia adicional */ Debug.Log("[CardSystem] Golpe de Suerte: pendiente PlayerToken"); });
        AddEvent("Traición Interna",      false, (p, r) => LoseRandomTile(p));
        AddEvent("Plaga",                 false, (p, r) => { /* TODO: producción DEs = 0 este turno */ Debug.Log("[CardSystem] Plaga: pendiente TurnManager"); });
        AddEvent("Emboscada",             false, (p, r) => { LoseRandomTile(p); Debug.Log("[CardSystem] Emboscada: rival elige la casilla (simplificado a aleatoria)"); });
        AddEvent("Deuda Pendiente",       false, (p, r) => p.SpendDE(3));
        AddEvent("Maldición Antigua",     false, (p, r) => p.RemovePower(2));

        // Ambos jugadores
        AddEvent("Tormenta del Reino",    true,  (p, r) => { TormentaDelReino(p); TormentaDelReino(r); });
        AddEvent("Crisis Económica",      true,  (p, r) => { /* TODO: producción aldeas = 0 */ Debug.Log("[CardSystem] Crisis Económica: pendiente TurnManager"); });
        AddEvent("Alianza Temporal",      true,  (p, r) => { /* TODO: bloquear combate este turno */ Debug.Log("[CardSystem] Alianza Temporal: pendiente TurnManager"); });
        AddEvent("Terremoto",             true,  (p, r) => { LoseRandomTiles(p, 3); LoseRandomTiles(r, 3); });
        AddEvent("Festival del Reino",    true,  (p, r) => { p.AddDE(3); r.AddDE(3); });
        AddEvent("Hambruna",              true,  (p, r) => { p.SpendDE(2); r.SpendDE(2); });
        AddEvent("Año de Abundancia",     true,  (p, r) => { /* TODO: producción ciudades ×2 */ Debug.Log("[CardSystem] Año de Abundancia: pendiente TurnManager"); });
        AddEvent("Marea de Cambio",       true,  (p, r) => MareaDelCambio(p, r));
        AddEvent("Mercado Negro",         true,  (p, r) => { /* TODO: opción de comprar 1 Poder = 3 DEs */ Debug.Log("[CardSystem] Mercado Negro: pendiente UI"); });
        AddEvent("Paz Forzada",           true,  (p, r) => { /* TODO: bloquear construcción y combate */ Debug.Log("[CardSystem] Paz Forzada: pendiente TurnManager"); });
    }

    void AddEvent(string title, bool affectsBoth, System.Action<PlayerData, PlayerData> effect)
    {
        eventDeck.Add(new EventCard { title = title, affectsBoth = affectsBoth, effect = effect });
    }

    // ── Efectos de carta ──────────────────────────

    void LoseRandomTile(PlayerData player)
    {
        var owned = new List<Tile>();
        foreach (Tile t in GridManager.Instance.grid)
            if (t.owner == player.owner && !t.hasBuilding)
                owned.Add(t);

        if (owned.Count == 0) return;
        var tile = owned[Random.Range(0, owned.Count)];
        tile.SetOwner(Tile.TileOwner.None);
        Debug.Log($"[CardSystem] {player.playerName} pierde casilla ({tile.gridX},{tile.gridZ})");
    }

    void LoseRandomTiles(PlayerData player, int count)
    {
        for (int i = 0; i < count; i++) LoseRandomTile(player);
    }

    void TormentaDelReino(PlayerData player)
    {
        int aldeas = 0;
        foreach (Tile t in GridManager.Instance.grid)
            if (t.owner == player.owner && t.buildingType == Tile.BuildingType.Aldea)
                aldeas++;
        if (aldeas > 0) player.SpendDE(aldeas);
        Debug.Log($"[CardSystem] Tormenta: {player.playerName} pierde {aldeas} DEs (una por aldea)");
    }

    void MareaDelCambio(PlayerData active, PlayerData rival)
    {
        // Líder pierde 2 Poder, último gana 2 Poder
        PlayerData leader   = active.currentPower >= rival.currentPower ? active : rival;
        PlayerData trailing = leader == active ? rival : active;
        leader.RemovePower(2);
        trailing.AddPower(2);
        Debug.Log($"[CardSystem] Marea: {leader.playerName} pierde 2 Poder, {trailing.playerName} gana 2 Poder");
    }

    // ── Helpers ───────────────────────────────────

    PlayerData GetRival(PlayerData player) =>
        player == TurnManager.Instance.hero ? TurnManager.Instance.villain : TurnManager.Instance.hero;

    void RefillDilemmaDeck()
    {
        dilemmaDeck.AddRange(dilemmaDiscard);
        dilemmaDiscard.Clear();
        Shuffle(dilemmaDeck);
        Debug.Log("[CardSystem] Mazo de dilemas recargado.");
    }

    void RefillEventDeck()
    {
        eventDeck.AddRange(eventDiscard);
        eventDiscard.Clear();
        Shuffle(eventDeck);
        Debug.Log("[CardSystem] Mazo de eventos recargado.");
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
