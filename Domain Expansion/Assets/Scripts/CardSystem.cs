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
        public string description;
        public bool affectsBoth;
        public System.Action<PlayerData, PlayerData> effect;
    }

    // ── Mazos ─────────────────────────────────────
    private List<DilemmaCard> dilemmaDeck   = new();
    private List<DilemmaCard> dilemmaDiscard = new();
    private List<EventCard>   eventDeck     = new();
    private List<EventCard>   eventDiscard  = new();

    // Set to true by CardUI so auto-resolve is skipped
    public bool hasUIListener = false;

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
        if (!hasUIListener)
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
            // Héroe: +2 Poder por coherencia. Villano: +1 Poder +1 DE
            if (player.role == PlayerData.Role.Hero)
            {
                player.AddPower(2);
                Debug.Log($"[CardSystem] Héroe coherente → +2 Poder bonus");
            }
            else
            {
                player.AddPower(1);
                player.AddDE(1);
                Debug.Log($"[CardSystem] Villano coherente → +1 Poder +1 DE bonus");
            }
        }
        else
        {
            player.ApplyMoralPenalty(); // -2 DEs
            player.RemovePower(1);     // -1 Poder adicional por incoherencia
            Debug.Log($"[CardSystem] Decisión contraria al rol → -2 DEs -1 Poder");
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
        AddEvent("Hallazgo Inesperado",   false, (p, r) => p.AddDE(4),           "Encontraste algo valioso. Ganás 4 DEs.");
        AddEvent("Refuerzos Misteriosos", false, (p, r) => p.AddPower(2),         "Aliados inesperados. Ganás 2 Poder.");
        AddEvent("Viento a Favor", false, (p, r) => TurnManager.Instance.SetExtraSteps(3), "El destino juega a tu favor. Tu próximo movimiento tiene 3 pasos extra.");
        AddEvent("Inspiración Repentina", false, (p, r) => TurnManager.Instance.SetBuildingDiscount(2), "Una idea brillante. Tu próxima construcción cuesta 2 DEs menos.");
        AddEvent("Golpe de Suerte", false, (p, r) => TurnManager.Instance.SetExtraSteps(DiceSystem.Instance.RollForCombat()), "La suerte sonríe. Tirás el dado una vez más y sumás los pasos.");
        AddEvent("Traición Interna",      false, (p, r) => LoseRandomTile(p),    "Una traición en tus filas. Perdés una casilla aleatoria.");
        AddEvent("Plaga", false, (p, r) => TurnManager.Instance.SetZeroDEProduction(), "Una enfermedad azota tu territorio. Tu producción de DEs es 0 este turno.");
        AddEvent("Emboscada",             false, (p, r) => LoseRandomTile(p),    "¡Te tendieron una trampa! Perdés una casilla aleatoria.");
        AddEvent("Deuda Pendiente",       false, (p, r) => p.SpendDE(3),          "Debés pagar lo que pediste. Perdés 3 DEs.");
        AddEvent("Maldición Antigua",     false, (p, r) => p.RemovePower(2),      "Una maldición cae sobre vos. Perdés 2 Poder.");

        // Ambos jugadores
        AddEvent("Tormenta del Reino",    true,  (p, r) => { TormentaDelReino(p); TormentaDelReino(r); },
                                                                                   "Una tormenta arrasa el reino. Ambos pierden 1 DE por cada aldea.");
        AddEvent("Crisis Económica", true, (p, r) => TurnManager.Instance.SetZeroAldeasProduction(), "El comercio colapsa. La producción de aldeas es 0 este turno.");
        AddEvent("Alianza Temporal", true, (p, r) => TurnManager.Instance.SetBlockCombat(), "Una tregua impuesta. Ningún enfrentamiento puede ocurrir este turno.");
        AddEvent("Terremoto",             true,  (p, r) => { LoseRandomTiles(p, 3); LoseRandomTiles(r, 3); },
                                                                                   "La tierra tiembla. Ambos pierden 3 casillas aleatorias.");
        AddEvent("Festival del Reino",    true,  (p, r) => { p.AddDE(3); r.AddDE(3); },
                                                                                   "¡Todo el pueblo celebra! Ambos ganan 3 DEs.");
        AddEvent("Hambruna",              true,  (p, r) => { p.SpendDE(2); r.SpendDE(2); },
                                                                                   "Escasea la comida. Ambos pierden 2 DEs.");
        AddEvent("Año de Abundancia", true, (p, r) => TurnManager.Instance.SetDoubleCiudadProduction(), "Cosechas abundantes. La producción de ciudades se duplica este turno.");
        AddEvent("Marea de Cambio",       true,  (p, r) => MareaDelCambio(p, r), "Las tornas cambian. El líder pierde 2 Poder, el rezagado gana 2 Poder.");
        AddEvent("Mercado Negro", true, (p, r) => { MercadoNegro(p); MercadoNegro(r); }, "Alguien ofrece un trato turbio. Podés comprar 1 Poder por 3 DEs.");
        AddEvent("Paz Forzada", true, (p, r) => { TurnManager.Instance.SetBlockCombat(); TurnManager.Instance.SetBlockBuilding(); },"Una paz impuesta. Nadie puede construir ni atacar este turno.");
    }

    void AddEvent(string title, bool affectsBoth, System.Action<PlayerData, PlayerData> effect, string description = "")
    {
        eventDeck.Add(new EventCard { title = title, description = description, affectsBoth = affectsBoth, effect = effect });
    }


    void MercadoNegro(PlayerData player)
    {
        if (player.currentDE >= 3)
        {
            player.SpendDE(3);
            player.AddPower(1);
            Debug.Log($"[CardSystem] Mercado Negro: {player.playerName} compró 1 Poder por 3 DEs");
        }
        else
        {
            Debug.Log($"[CardSystem] Mercado Negro: {player.playerName} no tiene suficientes DEs");
        }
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
