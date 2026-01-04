// =============================================================================
// GameState.cs - Game Data Storage
// =============================================================================
// This file contains all the data classes that represent a game in progress.
// Think of it as the "save file" - everything you'd need to recreate the game.
//
// KEY CLASSES:
// - Player: Which player (Yellow, Blue, Purple, Pink)
// - Tile: A letter placed on the board
// - Glyphling: A player's piece that moves and places tiles
// - GameState: The complete game (board, tiles, glyphlings, hands, scores)
//
// IMPORTANT:
// - This is pure C# - no Unity code here
// - GameState can be cloned for AI simulation (Clone() method)
// - The Board is shared between clones (it never changes during a game)
// =============================================================================

using System;
using System.Collections.Generic;

namespace Glyphtender.Core
{
    // =========================================================================
    // ENUMS - Simple types for game concepts
    // =========================================================================

    /// <summary>
    /// The players in the game. Values match array indices for easy lookup.
    /// Yellow always goes first. Games can have 2-4 players.
    /// </summary>
    public enum Player
    {
        Yellow = 0,  // Always plays first
        Blue = 1,    // Second player
        Purple = 2,  // Third player (3-4 player games only)
        Pink = 3     // Fourth player (4 player games only)
    }

    /// <summary>
    /// The two phases of a game:
    /// - Draft: Players take turns placing their glyphlings on the board
    /// - Play: Normal gameplay (move glyphling, place tile, score words)
    /// </summary>
    public enum GamePhase
    {
        Draft,  // Players placing glyphlings before game starts
        Play    // Normal turn-based gameplay
    }

    /// <summary>
    /// Game mode options - who's playing?
    /// This determines which players are human vs AI.
    /// </summary>
    public enum PlayMode
    {
        Local2P,    // Human vs Human (2 players, same device)
        Local3P,    // 3 humans, same device
        Local4P,    // 4 humans, same device
        VsAI,       // Human (Yellow) vs AI (Blue)
        AIvsAI      // Watch two AIs play each other
    }

    // =========================================================================
    // TILE CLASS
    // =========================================================================

    /// <summary>
    /// A letter tile that has been placed on the board.
    /// Tiles are immutable - once placed, they don't change.
    /// </summary>
    public class Tile
    {
        /// <summary>The letter on this tile (A-Z, or 'Q' for "Qu").</summary>
        public char Letter { get; }

        /// <summary>Who placed this tile - determines points when scoring words.</summary>
        public Player Owner { get; }

        /// <summary>Where this tile is on the board.</summary>
        public HexCoord Position { get; }

        public Tile(char letter, Player owner, HexCoord position)
        {
            Letter = letter;
            Owner = owner;
            Position = position;
        }
    }

    // =========================================================================
    // GLYPHLING CLASS
    // =========================================================================

    /// <summary>
    /// A glyphling is a player's piece on the board.
    /// Each player has 2 glyphlings. They move along leylines and cast (place) tiles.
    /// </summary>
    public class Glyphling
    {
        /// <summary>Which player owns this glyphling.</summary>
        public Player Owner { get; }

        /// <summary>
        /// Where this glyphling is on the board.
        /// Nullable because during draft phase, glyphlings start "in hand" (null).
        /// </summary>
        public HexCoord? Position { get; set; }

        /// <summary>
        /// Which of the player's glyphlings this is (0 or 1).
        /// Each player has exactly 2 glyphlings.
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// Creates a new glyphling.
        /// </summary>
        /// <param name="owner">Which player owns it</param>
        /// <param name="index">0 or 1 (first or second glyphling)</param>
        /// <param name="startPosition">Where to place it, or null for draft mode</param>
        public Glyphling(Player owner, int index, HexCoord? startPosition = null)
        {
            Owner = owner;
            Index = index;
            Position = startPosition;
        }

        /// <summary>
        /// Creates a copy of this glyphling.
        /// Used when cloning GameState for AI simulation.
        /// </summary>
        public Glyphling Clone()
        {
            return new Glyphling(Owner, Index, Position);
        }

        /// <summary>
        /// Returns true if this glyphling has been placed on the board.
        /// During draft phase, glyphlings are "in hand" until placed.
        /// </summary>
        public bool IsPlaced => Position.HasValue;
    }

    // =========================================================================
    // GAMESTATE CLASS - The main container for all game data
    // =========================================================================

    /// <summary>
    /// Complete game state - everything needed to represent a game in progress.
    ///
    /// This class is pure C# (no Unity) so it can be used for AI simulation.
    /// Call Clone() to create a copy for "what if" analysis.
    /// </summary>
    public class GameState
    {
        // =====================================================================
        // BOARD - The playing surface (shared, never changes during game)
        // =====================================================================

        /// <summary>
        /// The board definition (which hexes exist, their layout).
        /// This is shared between all clones since it never changes.
        /// </summary>
        public Board Board { get; }

        // =====================================================================
        // TILES - Letters placed on the board
        // =====================================================================

        /// <summary>
        /// All tiles currently on the board.
        /// Key = position, Value = the tile at that position.
        /// Use HasTile(position) to check if a tile exists.
        /// </summary>
        public Dictionary<HexCoord, Tile> Tiles { get; }

        // =====================================================================
        // GLYPHLINGS - Player pieces
        // =====================================================================

        /// <summary>
        /// All glyphlings in the game (2 per player, so 4-8 total).
        /// Use GetPlayerGlyphlings(player) to get a specific player's pieces.
        /// </summary>
        public List<Glyphling> Glyphlings { get; }

        // =====================================================================
        // PLAYER HANDS - Letters each player can use
        // =====================================================================

        /// <summary>
        /// Each player's hand of letter tiles (8 tiles per player).
        /// Key = player, Value = list of letters in their hand.
        /// Letters are drawn from TileBag when placed.
        /// </summary>
        public Dictionary<Player, List<char>> Hands { get; }

        // =====================================================================
        // TILE BAG - Pool of letters to draw from
        // =====================================================================

        /// <summary>
        /// The bag of remaining tiles to draw from.
        /// When a player places a tile, they draw a new one from here.
        /// Game ends when bag is empty and a player can't play.
        /// </summary>
        public List<char> TileBag { get; }

        // =====================================================================
        // SCORES - Points for each player
        // =====================================================================

        /// <summary>
        /// Current score for each player.
        /// Points come from:
        /// - Forming words (letter values)
        /// - Tangle bonus (opponent's glyphling gets trapped)
        /// </summary>
        public Dictionary<Player, int> Scores { get; }

        // =====================================================================
        // TURN TRACKING
        // =====================================================================

        /// <summary>Whose turn is it right now?</summary>
        public Player CurrentPlayer { get; set; }

        /// <summary>
        /// What turn number are we on? Starts at 1.
        /// Increments after each player takes a turn.
        /// </summary>
        public int TurnNumber { get; set; }

        /// <summary>Is the game finished?</summary>
        public bool IsGameOver { get; set; }

        /// <summary>How many players in this game (2, 3, or 4).</summary>
        public int PlayerCount { get; }

        // =====================================================================
        // GAME PHASE
        // =====================================================================

        /// <summary>
        /// Current phase: Draft (placing glyphlings) or Play (normal turns).
        /// </summary>
        public GamePhase Phase { get; set; }

        // =====================================================================
        // DRAFT STATE - Only used during draft phase
        // =====================================================================

        /// <summary>
        /// Which draft pick we're on (0 to totalPicks-1).
        /// Each player places 2 glyphlings, so for 2 players there are 4 picks total.
        /// </summary>
        public int DraftPickNumber { get; set; }

        /// <summary>
        /// Direction of snake draft: 1 = forward, -1 = backward.
        /// Snake draft means: P1, P2, P3, P4, P4, P3, P2, P1 for fair placement.
        /// </summary>
        public int DraftDirection { get; set; }

        // =====================================================================
        // COMPUTED PROPERTIES
        // =====================================================================

        /// <summary>
        /// Returns all players active in this game.
        /// For 2-player game: Yellow, Blue
        /// For 4-player game: Yellow, Blue, Purple, Pink
        /// </summary>
        public IEnumerable<Player> ActivePlayers
        {
            get
            {
                for (int i = 0; i < PlayerCount; i++)
                {
                    yield return (Player)i;
                }
            }
        }

        /// <summary>
        /// Gets the player whose turn it is to place a glyphling during draft.
        /// Uses "snake draft" order for fairness:
        /// 2 players: Yellow, Blue, Blue, Yellow
        /// 4 players: Yellow, Blue, Purple, Pink, Pink, Purple, Blue, Yellow
        /// </summary>
        public Player CurrentDrafter
        {
            get
            {
                // Figure out where we are in the draft cycle
                int roundPosition = DraftPickNumber % (PlayerCount * 2);
                int playerIndex;

                if (roundPosition < PlayerCount)
                {
                    // First half: go forward (0, 1, 2, 3...)
                    playerIndex = roundPosition;
                }
                else
                {
                    // Second half: go backward (...3, 2, 1, 0)
                    playerIndex = (PlayerCount * 2 - 1) - roundPosition;
                }

                return (Player)playerIndex;
            }
        }

        // =====================================================================
        // CONSTRUCTORS
        // =====================================================================

        /// <summary>
        /// Creates a new game state with empty data.
        /// Usually you'd use GameRules.CreateNewGame() instead.
        /// </summary>
        /// <param name="board">The board layout to use</param>
        /// <param name="playerCount">How many players (2-4)</param>
        public GameState(Board board, int playerCount = 2)
        {
            Board = board;
            PlayerCount = playerCount;

            // Initialize all collections
            Tiles = new Dictionary<HexCoord, Tile>();
            Glyphlings = new List<Glyphling>();
            TileBag = new List<char>();

            // Set up per-player data
            Hands = new Dictionary<Player, List<char>>();
            Scores = new Dictionary<Player, int>();
            for (int i = 0; i < playerCount; i++)
            {
                Hands[(Player)i] = new List<char>();
                Scores[(Player)i] = 0;
            }

            // Set starting values
            CurrentPlayer = Player.Yellow;  // Yellow always goes first
            TurnNumber = 1;
            IsGameOver = false;
            Phase = GamePhase.Play;  // Default to Play for backward compatibility
            DraftPickNumber = 0;
            DraftDirection = 1;
        }

        /// <summary>
        /// Private constructor for cloning - doesn't initialize collections.
        /// </summary>
        private GameState(Board board, int playerCount, bool forClone)
        {
            Board = board;
            PlayerCount = playerCount;
            Tiles = new Dictionary<HexCoord, Tile>();
            Glyphlings = new List<Glyphling>();
            Hands = new Dictionary<Player, List<char>>();
            TileBag = new List<char>();
            Scores = new Dictionary<Player, int>();
        }

        // =====================================================================
        // CLONE - Create a copy for AI simulation
        // =====================================================================

        /// <summary>
        /// Creates a deep copy of the game state.
        /// Used by AI to simulate moves without affecting the real game.
        ///
        /// What's shared: Board (it never changes)
        /// What's copied: Everything else (tiles, glyphlings, hands, scores)
        /// </summary>
        public GameState Clone()
        {
            var clone = new GameState(Board, PlayerCount, forClone: true);

            // Copy tiles (Tile objects are immutable, so we can reuse them)
            foreach (var kvp in Tiles)
            {
                clone.Tiles[kvp.Key] = kvp.Value;
            }

            // Copy glyphlings (need new instances since Position can change)
            foreach (var g in Glyphlings)
            {
                clone.Glyphlings.Add(g.Clone());
            }

            // Copy hands (need new lists since they change during play)
            foreach (var player in ActivePlayers)
            {
                clone.Hands[player] = new List<char>(Hands[player]);
            }

            // Copy tile bag
            clone.TileBag.AddRange(TileBag);

            // Copy scores
            foreach (var player in ActivePlayers)
            {
                clone.Scores[player] = Scores[player];
            }

            // Copy simple values
            clone.CurrentPlayer = CurrentPlayer;
            clone.TurnNumber = TurnNumber;
            clone.IsGameOver = IsGameOver;
            clone.Phase = Phase;
            clone.DraftPickNumber = DraftPickNumber;
            clone.DraftDirection = DraftDirection;

            return clone;
        }

        // =====================================================================
        // QUERY METHODS - Finding things in the game state
        // =====================================================================

        /// <summary>
        /// Gets all glyphlings belonging to a specific player.
        /// Each player has 2 glyphlings.
        /// </summary>
        public IEnumerable<Glyphling> GetPlayerGlyphlings(Player player)
        {
            foreach (var g in Glyphlings)
            {
                if (g.Owner == player)
                    yield return g;
            }
        }

        /// <summary>
        /// Gets the glyphling at a specific position, or null if none there.
        /// </summary>
        public Glyphling GetGlyphlingAt(HexCoord position)
        {
            foreach (var g in Glyphlings)
            {
                if (g.Position.HasValue && g.Position.Value == position)
                    return g;
            }
            return null;
        }

        /// <summary>
        /// Returns true if there's a tile at this position.
        /// </summary>
        public bool HasTile(HexCoord position)
        {
            return Tiles.ContainsKey(position);
        }

        /// <summary>
        /// Returns true if there's a glyphling at this position.
        /// </summary>
        public bool HasGlyphling(HexCoord position)
        {
            return GetGlyphlingAt(position) != null;
        }

        /// <summary>
        /// Returns true if this hex has nothing on it (no tile, no glyphling).
        /// Used to check valid cast positions.
        /// </summary>
        public bool IsEmpty(HexCoord position)
        {
            return !HasTile(position) && !HasGlyphling(position);
        }

        // =====================================================================
        // DRAFT HELPERS
        // =====================================================================

        /// <summary>
        /// Gets the next glyphling that hasn't been placed yet for a player.
        /// Returns null if both of their glyphlings are already on the board.
        /// </summary>
        public Glyphling GetNextUnplacedGlyphling(Player player)
        {
            foreach (var g in Glyphlings)
            {
                if (g.Owner == player && !g.IsPlaced)
                    return g;
            }
            return null;
        }

        /// <summary>
        /// Returns true if all glyphlings have been placed on the board.
        /// When this becomes true during draft, the game transitions to Play phase.
        /// </summary>
        public bool AllGlyphlingsPlaced
        {
            get
            {
                foreach (var g in Glyphlings)
                {
                    if (!g.IsPlaced)
                        return false;
                }
                return true;
            }
        }
    }
}
