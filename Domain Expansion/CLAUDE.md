# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

**DE-itas: Dominio y Decisión** — 2-player turn-based territorial strategy game. Unity 6, URP, 3D, PC. Players are Hero and Villain competing to reach a dynamic Power goal by dominating tiles, building settlements, and resolving card events.

## Environment

- **Unity 6** (6000.x), Universal Render Pipeline, New Input System package
- **No build/test CLI** — compile and run through the Unity Editor. Check the Console for errors after code changes.
- Scene: `Assets/Scenes/MainScene.unity`

## Critical: Input System

**Always** use `UnityEngine.InputSystem`. **Never** use the legacy API.

```csharp
// ✅ Correct
Mouse.current.leftButton.wasPressedThisFrame
Mouse.current.position.ReadValue()
Mouse.current.scroll.ReadValue().y
Keyboard.current.spaceKey.wasPressedThisFrame

// ❌ Wrong — will not compile or behave unexpectedly
Input.GetMouseButtonDown(0)
Input.mousePosition
Input.GetAxis("Mouse ScrollWheel")
```

## Architecture

### Singletons
`GridManager`, `TurnManager`, and `DiceSystem` all use the standard singleton pattern. Access via `X.Instance`.

**Execution order matters:**
1. `GridManager.Awake()` — generates the grid (must run first)
2. `TurnManager.Start()` — places tokens, references `GridManager.Instance`
3. `GameUI.Start()` — subscribes to events, references `TurnManager.Instance`

Never access `GridManager.Instance` from another `Awake()` — use `Start()`.

### Tile ownership and visuals
`Tile.SetOwner(TileOwner)` automatically calls `RefreshVisuals()`, which blends the tile's type color with yellow (Hero) or blue (Villain). Always go through `SetOwner()` — don't set `owner` directly.

### Raycast layer mask
`GridManager` uses `tileLayerMask = ~LayerMask.GetMask("Token")` so raycasts hit tiles and ignore token capsules. **HeroToken, VillainToken, and their Visual children must be on Layer "Token".**

### Token positioning
```csharp
float tileTopY = tile.transform.position.y + tile.transform.localScale.y / 2f;
transform.position = new Vector3(tile.transform.position.x, tileTopY + tokenHeight, tile.transform.position.z);
```
Tiles have `localScale.y = 0.15f`, so `tileTopY` is not zero.

### Turn flow
```
StartOfTurn → (produce DEs, reset dice) →
RollDice → (player presses button) →
Action → (step-by-step movement via PlayerToken) →
EndOfTurn → (check victory, swap player, focus camera)
```
`TurnManager.RollDiceAndMove()` is wired to the UI "Tirar Dado" button. `EndTurn()` is wired to Space and a UI button.

### Step-by-step movement
`PlayerToken` uses static fields (`selectedToken`, `remainingSteps`, `currentPath`) so only one token is ever active. `ShowReachableTiles(diceRoll)` starts a move; each `TakeStep()` decrements `remainingSteps` and re-highlights adjacent tiles. `currentPath` blocks backtracking. When `remainingSteps == 0`, calls `TurnManager.ConfirmActionUsed()`.

## What's Implemented vs Pending

**Implemented:** Grid generation, isometric camera (rotate/zoom/reset/focus), step-by-step movement with arc animation, tile ownership coloring, turn phases, dice rolling, basic UI (DEs + HP + turn banner).

**Not yet implemented (in priority order):**
1. Power system — replace HP in `PlayerData` with `currentPower`/`AddPower()`; dynamic goal in `TurnManager`; update `GameUI`
2. `TileResolver.cs` — resolve tile on movement end (dominate, combat, card, strategic)
3. `CombatSystem.cs` — dice vs dice
4. `BuildingSystem.cs` — villages/cities, correct DE production per building
5. `CardSystem.cs` — 10 Moral Dilemma cards + 20 World Event cards
6. `StrategicLocation.cs` — 5 location types with effects and upgrades
7. `FogOfWar.cs` — radius-2 reveal on move
8. `GameSetup.cs` — start screen: duration, difficulty, role assignment, corner pick
9. `VictorySystem.cs` — Power goal, timer, surrender

## Inspector Values vs Design Doc

`GridManager` currently has `columns=12, rows=10` and `DiceSystem` has `diceFaces=6` — these are reduced values for testing. The design calls for **30×36** and **d12**. Don't hardcode these numbers; always read from `GridManager.Instance.columns/rows` and `DiceSystem.Instance.diceFaces`.

## Scene Hierarchy Quick Reference

| GameObject | Key Component | Notes |
|---|---|---|
| Main Camera | `IsometricCamera` | Tag: MainCamera |
| GridManager | `GridManager` | Singleton, generates board in Awake |
| Hero / Villain | `PlayerData` | No visual; data only |
| HeroToken / VillainToken | `PlayerToken` | Layer: Token |
| HeroToken/Visual | Capsule | Layer: Token, scale 0.8 |
| TurnManager | `TurnManager` | Singleton |
| DiceSystem | `DiceSystem` | Singleton, diceFaces=12 in production |
| Canvas | `GameUI` | Screen Space Overlay |
