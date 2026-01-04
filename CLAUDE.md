# The Glyphtender's Trial - Project Context

## User Commands
Quick commands the user can say:
- **"commit"** - Stage all changes and commit with descriptive message
- **"look at handoff"** or **"check handoff"** - Read HANDOFF.md for Claude Chat context
- **"status"** - Show git status and summary of current work
- **"push"** - Push commits to remote

---

## Claude Code Session Process

### At Session Start
1. Read this file (CLAUDE.md) for project context
2. Check `HANDOFF.md` if user mentions "look at handoff" or starts with context from Claude Chat
3. Review recent git commits to understand recent changes

### At Session End (Before Each Commit/Push)
1. Update the "Current Status" section if major features were added
2. Update "Known Issues" if bugs were found or fixed
3. Add any important implementation details discovered
4. If significant decisions were made, note them in "Recent Decisions" section below

### Handoff File
Location: `HANDOFF.md` (same folder as this file)
- Created by Claude Chat with context about vision, goals, and decisions
- Read this when user says "look at handoff" or "check handoff"
- Contains information that doesn't fit in code comments

---

## Codebase Documentation
**All code files are comprehensively documented** with file headers explaining:
- File purpose and responsibilities
- Key classes and their roles
- Architecture relationships
- Input/output flow where relevant

When exploring unfamiliar code, **read the file header first** - it provides context anchoring.

---

## Overview
A strategic word game played on a 92-hex flat-top hexagonal grid. Two players (Yellow and Blue) each control 2 Glyphlings that move along leylines and cast letter tiles to form words.

## Architecture
**Core Principle:** Game logic (Core/) is pure C# with NO Unity dependencies. Unity layer handles rendering, input, and UI only.

## File Reference

### Core/ - Pure C# Game Logic (no Unity dependencies)

| File | What it does |
|------|-------------|
| **Board.cs** | HexCoord struct, hex grid definition, neighbor calculation, leyline traversal, distance formulas |
| **GameState.cs** | Tile/Glyphling/GameState classes, all game data (hands, scores, tiles on board), game phase tracking |
| **GameRules.cs** | Static validation (valid moves, valid casts), state mutation (execute moves), draft placement rules |
| **WordScorer.cs** | Dictionary loading (63K words), word detection along leylines, scoring calculation, ownership bonuses |
| **TangleChecker.cs** | Detects when glyphlings are trapped (no valid moves), awards +10 to opponent |

### Core/ - AI System

| File | What it does |
|------|-------------|
| **Personality.cs** | 13 personality traits (0-10 scale), 8 presets (Bully, Scholar, etc.), dynamic trait shifting based on game state |
| **AIConstants.cs** | Centralized tuning values for AI behavior (weights, thresholds, bonuses) |
| **AIPerception.cs** | Fuzzy perception of game state: estimated scores, hand quality, letter junk assessment, pressure detection |
| **AIMoveEvaluator.cs** | Scores candidate moves using 12 weighted factors, applies personality influence |
| **AIBrain.cs** | Main AI decision pipeline: generates candidates, evaluates, selects best move |
| **TrapDetector.cs** | Analyzes opponent movement restrictions for Bully personality |
| **ContestDetector.cs** | Finds denial opportunities (blocking opponent's leylines) |
| **SetupDetector.cs** | Evaluates future word potential for Builder personality (gaps, pillars, intersections) |

### Core/Stats/ - Game Statistics (pure C#)

| File | What it does |
|------|-------------|
| **StatsDataStructure.cs** | Core data types: PlayerInfo, WordScored, TangleEvent, MoveRecord, GameResult |
| **GameHistory.cs** | Complete game record: players, moves, initial hands, timestamps |
| **PlayerGameStats.cs** | Single game stats: words formed, scores, tangles, blocking moves |
| **GameStatsCalculator.cs** | Computes PlayerGameStats from GameHistory after game ends |
| **LifetimeStats.cs** | Cumulative player stats across all games: win rates, averages, records |
| **LifetimeStatsUpdater.cs** | Updates LifetimeStats after each completed game |
| **RadarChartCalculator.cs** | Computes 6-axis radar chart values from lifetime stats |
| **LeylineDetector.cs** | Detects if cast positions block opponent leylines (for blocking stats) |

### Unity/ - Game Control & Rendering

| File | What it does |
|------|-------------|
| **GameManager.cs** | Central coordinator: turn state machine, player turns, events, input mode switching. **The hub everything connects to.** |
| **BoardRenderer.cs** | Creates hex GameObjects, renders tiles/glyphlings, manages highlights, ghost previews, trapped pulse effect |
| **HexCoordConverter.cs** | Converts between HexCoord (grid) and Vector3 (world position) |
| **HandController.cs** | Renders player's letter tiles in hand, cycle mode for discarding tiles |
| **ScoreDisplay.cs** | Shows player scores, turn indicator, tangle markers |
| **WordHighlighter.cs** | Highlights valid words on board when previewing moves |

### Unity/ - Input Handling

| File | What it does |
|------|-------------|
| **HexClickHandler.cs** | Tap-mode input: clicking hexes to select glyphling, destination, cast position |
| **HexDragHandler.cs** | Drag-mode input: dragging glyphlings to move them |
| **HandTileDragHandler.cs** | Drag-mode input: dragging letter tiles from hand to cast position |
| **TouchInputController.cs** | Multi-touch handling: pinch zoom, two-finger pan for board navigation |
| **InputStateManager.cs** | Tracks global input state: what's being dragged, prevents conflicts |
| **InputUtility.cs** | Helper: converts screen coordinates to world positions on board plane |

### Unity/ - AI Integration

| File | What it does |
|------|-------------|
| **AIManager.cs** | Manages AI controllers for both players, supports human vs AI / AI vs AI / human vs human |
| **AIController.cs** | Executes one AI player's turn with coroutines for smooth animation, configurable think time |

### Unity/ - UI & Menus

| File | What it does |
|------|-------------|
| **GameUIController.cs** | In-game UI: confirm/cancel buttons, menu button, positioned relative to screen edges |
| **MenuController.cs** | Pause menu: settings, AI options, abandon game |
| **MainMenuScreen.cs** | Title screen: new game, resume, player count selection |
| **EndGameScreen.cs** | Victory/defeat screen with stats summary |
| **SettingsManager.cs** | Persists user preferences (drag offset, AI settings) via PlayerPrefs |
| **GameSettings.cs** | Static access to runtime settings (drag offset for touch input) |
| **UIScaler.cs** | Responsive scaling for portrait/landscape, different aspect ratios |

### Unity/ - Camera & Animation

| File | What it does |
|------|-------------|
| **CameraController.cs** | Board camera zoom/pan, portrait vs landscape framing, smooth transitions |
| **TweenManager.cs** | Simple position animation system with smoothstep easing |

### Unity/Stats/ - Stats Persistence

| File | What it does |
|------|-------------|
| **GameHistoryManager.cs** | Unity bridge for stats: tracks moves during play, triggers calculation on game end |
| **StatsPersistence.cs** | Saves/loads stats to JSON files, supports game save/resume for app backgrounding |

### Future/ - Not Yet Integrated

| File | What it does |
|------|-------------|
| **Core/Future/AIWordDetector.cs** | Advanced AI: finds "almost-words" (one letter from completion), threat detection |
| **Unity/Future/DraftManager.cs** | Template for extracting draft logic from GameManager |

## Coordinate System
- **11 columns** (0-10), corresponding to C1-C11 in game notation
- **Rows** are 0-indexed from each column's start position
- Column heights: `{ 5, 8, 9, 10, 9, 10, 9, 10, 9, 8, 5 }` = 92 hexes
- Start rows: `{ 3, 1, 1, 0, 1, 0, 1, 0, 1, 1, 3 }` (centered vertically)

### Converting Game Notation to Code
- C4-3 → HexCoord(3, 2)  // column index = notation - 1, row = notation - 1
- C8-8 → HexCoord(7, 7)

## Starting Positions
```csharp
YellowStartPositions = { new HexCoord(3, 7), new HexCoord(7, 2) }  // C4-8, C8-3
BlueStartPositions = { new HexCoord(3, 2), new HexCoord(7, 7) }    // C4-3, C8-8
```

## Game Rules
- **Hand size:** 8 tiles per player
- **Movement:** Glyphlings move along straight leylines (6 directions), blocked by tiles and other glyphlings
- **Casting:** After moving, cast a letter to an adjacent empty hex
- **Scoring:** Words formed along leylines score letter point values
- **Tangle:** A trapped glyphling (no valid moves) gives opponent +10 points
- **Qu:** Treated as single tile worth 10 points

## Flat-Top Hex Directions
Six directions for movement/leylines (needs verification - may have bugs):
- East, Northeast, Northwest, West, Southwest, Southeast

## Current Status
- ✅ Core game logic ported to C#
- ✅ Board renders correctly with 92 hexes
- ✅ Glyphlings spawn at correct positions
- ✅ Dictionary loaded (63,612 words)
- ✅ AI system ported (personalities, perception, evaluation)
- ✅ Draft phase implemented (snake draft for 2-4 players)
- ✅ Stats tracking system implemented
- ✅ All code files documented with comprehensive headers
- ⏳ **NEXT:** Online multiplayer implementation

## Known Issues
1. **Hex directions may be incorrect** - The leyline movement paths don't work correctly after fixing the board layout. Need to verify/fix `HexCoord.Directions` array.

## Multiplayer Preparation Notes
The codebase is well-prepared for online multiplayer:

### Architecture Advantages
- **Pure Core layer** - GameState, GameRules, Board are Unity-independent, perfect for server-side validation
- **GameState is serializable** - Can be sent over network
- **Turn-based structure** - Natural fit for client-server model
- **Event-driven** - GameManager events can trigger network sync

### Key Integration Points
| Component | Role in Multiplayer |
|-----------|---------------------|
| `GameState` | Authoritative state, synced from server |
| `GameRules` | Server-side validation of all moves |
| `GameManager` | Will need to distinguish local vs remote players |
| `AIController` | Can run on server for AI opponents |
| `GameHistoryManager` | Already tracks moves - useful for replay/reconnection |
| `StatsPersistence` | Local stats only; server would have separate system |

### What Needs to Change
1. **GameManager.cs** - Add network awareness (is this player local or remote?)
2. **Input handlers** - Only accept input for local player
3. **Move confirmation** - Wait for server validation before applying
4. **State sync** - Apply authoritative state from server
5. **Lobby/matchmaking** - New UI screens needed

### Suggested Multiplayer Architecture
```
Client                          Server
------                          ------
Local input → Send move -----→ Validate with GameRules
                               Apply to GameState
Apply state ←--- Broadcast ←-- Broadcast new state
```

## Important Implementation Details

### Distance Calculation
Always use `HexCoord.DistanceTo()` for hex distance - it uses the correct cube-coordinate formula.

### Key Classes by Responsibility
| Class | Responsibility |
|-------|----------------|
| `GameState` | All game data (tiles, glyphlings, hands, scores) |
| `GameRules` | Static validation and state mutation |
| `GameManager` | Unity coordinator, turn state machine, events |
| `AIBrain` | AI decision making, uses Personality + Perception |
| `BoardRenderer` | Visual rendering of board, tiles, glyphlings |

### GameManager Events (subscribe to these for updates)
- `OnGameStateChanged` - Any state change
- `OnSelectionChanged` - Player selection changed
- `OnTurnEnded` - Turn completed
- `OnGameEnded` - Game over
- `OnDraftComplete` - Draft phase finished

### Future Refactoring (templates in Scripts/*/Future/)
- `AIWordDetector.cs` - Advanced word detection for AI (not yet integrated)
- `DraftManager.cs` - Extract draft logic from GameManager

## Python Prototype Reference
Full Python prototype exists with:
- Complete AI personality system (10 traits, 8 presets)
- Fuzzy perception, threat assessment, zone detection
- Tactical search for forcing moves
- See transcripts in Documents/ for details

## Recent Decisions
<!-- Add dated entries here when significant decisions are made -->
- **2026-01-03**: Comprehensive documentation added to all 48 code files (file headers with context anchoring)
- **2025-01-03**: Consolidated duplicate HexDistance code into HexCoord.DistanceTo()
- **2025-01-03**: Moved unused AIWordDetector to Future/ folder (not deleted, may integrate later)
- **2025-01-03**: PlayMode enum moved from Unity layer to Core layer

## Key Files
- `Documents/ARCHITECTURE.md` - Full architecture documentation
- `Documents/transcripts/` - Complete conversation history with design decisions

## Unity Setup
- Unity 2022.3 LTS (2022.3.62f1)
- 3D Built-in Render Pipeline
- Camera: position (7.5, 20, 8.5), rotation (90, 180, 0)

## Repository
https://github.com/TheBlueMuzzy/Glyphtender/
