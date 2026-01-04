// =============================================================================
// GameRules.cs - Game Logic and Validation
// =============================================================================
// This file contains ALL the rules of the game:
// - Creating new games (with or without draft phase)
// - Validating moves (where can a glyphling go?)
// - Validating casts (where can a tile be placed?)
// - Executing moves (actually moving and placing)
// - Turn management (ending turns, switching players)
//
// KEY PRINCIPLE: This is a STATIC class - no instances, just functions.
// Call like: GameRules.GetValidMoves(state, glyphling)
//
// IMPORTANT RULES SUMMARY:
// - Glyphlings move in straight lines (leylines) until blocked
// - Blocked by: board edge, tiles, other glyphlings
// - Casting: place tile on empty hex along leyline from glyphling
// - Can cast THROUGH your own tiles/glyphlings, but not opponents'
// - Draft: place glyphlings on interior hexes, not adjacent to others
// =============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace Glyphtender.Core
{
    /// <summary>
    /// Static class containing all game rules.
    /// No state of its own - operates on GameState objects passed to it.
    /// </summary>
    public static class GameRules
    {
        // =====================================================================
        // CONSTANTS - Magic numbers for the game
        // =====================================================================

        /// <summary>How many tiles each player holds in their hand.</summary>
        public const int HandSize = 8;

        /// <summary>How many glyphlings each player controls.</summary>
        public const int GlyphlingsPerPlayer = 2;

        // =====================================================================
        // LETTER DISTRIBUTION
        // =====================================================================
        // Standard Scrabble-like distribution, 120 tiles total.
        // 'Q' is actually "Qu" when displayed (worth 10 points).
        // =====================================================================

        private static readonly Dictionary<char, int> LetterDistribution = new Dictionary<char, int>
        {
            // Common vowels
            {'A', 9}, {'E', 12}, {'I', 9}, {'O', 8}, {'U', 4},
            // Common consonants
            {'N', 6}, {'R', 6}, {'T', 6}, {'L', 4}, {'S', 4}, {'D', 4},
            // Medium frequency
            {'G', 3}, {'B', 2}, {'C', 2}, {'M', 2}, {'P', 2}, {'F', 2},
            {'H', 2}, {'V', 2}, {'W', 2}, {'Y', 2},
            // Rare letters
            {'K', 1}, {'J', 1}, {'X', 1}, {'Q', 1}, {'Z', 1}
        };

        // =====================================================================
        // GAME CREATION
        // =====================================================================

        /// <summary>
        /// Creates a new 2-player game on small board with no draft phase.
        /// This is the backward-compatible version for quick testing.
        /// </summary>
        public static GameState CreateNewGame(Random random = null)
        {
            return CreateNewGame(BoardSize.Small, 2, random);
        }

        /// <summary>
        /// Creates a new game with specified settings, no draft phase.
        /// Glyphlings are placed automatically in symmetric positions.
        /// </summary>
        /// <param name="boardSize">Small or Large board</param>
        /// <param name="playerCount">2, 3, or 4 players</param>
        /// <param name="random">Random source for tile shuffling (null = new Random)</param>
        public static GameState CreateNewGame(BoardSize boardSize, int playerCount = 2, Random random = null)
        {
            random = random ?? new Random();
            var board = new Board(boardSize);
            var state = new GameState(board, playerCount);

            // Set up the game
            InitializeTileBag(state, random);      // Fill and shuffle tile bag
            PlaceStartingGlyphlings(state);         // Place glyphlings in default positions
            DealInitialHands(state);                // Give each player 8 tiles

            state.Phase = GamePhase.Play;           // Skip draft, go straight to playing
            return state;
        }

        /// <summary>
        /// Creates a new game WITH draft phase.
        /// Players will take turns placing their glyphlings before the game starts.
        /// Hands are dealt AFTER draft completes.
        /// </summary>
        public static GameState CreateNewGameWithDraft(BoardSize boardSize, int playerCount = 2, Random random = null)
        {
            random = random ?? new Random();
            var board = new Board(boardSize);
            var state = new GameState(board, playerCount);

            // Set up partial game state
            InitializeTileBag(state, random);      // Fill and shuffle tile bag
            CreateUnplacedGlyphlings(state);        // Create glyphlings but don't place them
            // NOTE: Don't deal hands yet - that happens after draft completes

            state.Phase = GamePhase.Draft;          // Start in draft phase
            state.DraftPickNumber = 0;              // First pick
            return state;
        }

        // =====================================================================
        // SETUP HELPERS
        // =====================================================================

        /// <summary>
        /// Fills the tile bag with letters according to distribution, then shuffles.
        /// Uses Fisher-Yates shuffle for proper randomization.
        /// </summary>
        private static void InitializeTileBag(GameState state, Random random)
        {
            // Add all letters according to their distribution count
            foreach (var pair in LetterDistribution)
            {
                for (int i = 0; i < pair.Value; i++)
                {
                    state.TileBag.Add(pair.Key);
                }
            }

            // Fisher-Yates shuffle - the correct way to shuffle an array
            // Goes backwards through array, swapping each element with a random earlier one
            for (int i = state.TileBag.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);  // Random index from 0 to i (inclusive)
                // Swap elements at i and j
                char temp = state.TileBag[i];
                state.TileBag[i] = state.TileBag[j];
                state.TileBag[j] = temp;
            }
        }

        /// <summary>
        /// Creates glyphling objects without placing them on the board.
        /// Used for draft mode - glyphlings start "in hand".
        /// </summary>
        private static void CreateUnplacedGlyphlings(GameState state)
        {
            foreach (var player in state.ActivePlayers)
            {
                for (int g = 0; g < GlyphlingsPerPlayer; g++)
                {
                    // Position is null = not placed yet
                    state.Glyphlings.Add(new Glyphling(player, g, null));
                }
            }
        }

        /// <summary>
        /// Places glyphlings in pre-calculated starting positions.
        /// Used when skipping draft phase.
        /// </summary>
        private static void PlaceStartingGlyphlings(GameState state)
        {
            var positions = GetStartingPositionsForPlayerCount(state.Board, state.PlayerCount);

            int posIndex = 0;
            foreach (var player in state.ActivePlayers)
            {
                for (int g = 0; g < GlyphlingsPerPlayer; g++)
                {
                    state.Glyphlings.Add(new Glyphling(player, g, positions[posIndex]));
                    posIndex++;
                }
            }
        }

        // =====================================================================
        // STARTING POSITION CALCULATION
        // =====================================================================
        // These methods figure out fair starting positions for glyphlings.
        // The goal is symmetric placement so no player has an advantage.
        // =====================================================================

        /// <summary>
        /// Calculates the 4 starting positions for a 2-player game.
        /// Yellow gets diagonal from top-left to bottom-right.
        /// Blue gets diagonal from bottom-left to top-right.
        /// </summary>
        public static (HexCoord Yellow1, HexCoord Yellow2, HexCoord Blue1, HexCoord Blue2) GetStartingPositions(Board board)
        {
            // Get all interior hexes (not on the edge) sorted for consistency
            var interiorHexes = board.InteriorHexes.ToList();

            // Find columns at roughly 1/4 and 3/4 across the board
            // This places glyphlings away from edges and from each other
            int leftCol = board.Columns / 4;
            int rightCol = board.Columns - 1 - (board.Columns / 4);

            // Get interior hexes in those columns, sorted by row
            var leftColumnHexes = interiorHexes
                .Where(h => h.Column == leftCol)
                .OrderBy(h => h.Row)
                .ToList();

            var rightColumnHexes = interiorHexes
                .Where(h => h.Column == rightCol)
                .OrderBy(h => h.Row)
                .ToList();

            // If a column doesn't have enough interior hexes, adjust
            // This can happen with unusual board shapes
            if (leftColumnHexes.Count < 2)
            {
                leftCol++;
                leftColumnHexes = interiorHexes
                    .Where(h => h.Column == leftCol)
                    .OrderBy(h => h.Row)
                    .ToList();
            }

            if (rightColumnHexes.Count < 2)
            {
                rightCol--;
                rightColumnHexes = interiorHexes
                    .Where(h => h.Column == rightCol)
                    .OrderBy(h => h.Row)
                    .ToList();
            }

            // Pick positions at opposite ends of each column for diagonal layout
            // Yellow: bottom of left column, top of right column (diagonal \)
            // Blue: top of left column, bottom of right column (diagonal /)
            var yellow1 = leftColumnHexes[leftColumnHexes.Count - 1];  // Bottom of left
            var yellow2 = rightColumnHexes[0];                         // Top of right
            var blue1 = leftColumnHexes[0];                            // Top of left
            var blue2 = rightColumnHexes[rightColumnHexes.Count - 1];  // Bottom of right

            return (yellow1, yellow2, blue1, blue2);
        }

        /// <summary>
        /// Gets starting positions for any number of players (2-4).
        /// Distributes glyphlings evenly around the board.
        /// </summary>
        public static List<HexCoord> GetStartingPositionsForPlayerCount(Board board, int playerCount)
        {
            // For 2 players, use the simple diagonal layout
            if (playerCount == 2)
            {
                var pos = GetStartingPositions(board);
                return new List<HexCoord> { pos.Yellow1, pos.Yellow2, pos.Blue1, pos.Blue2 };
            }

            // For 3-4 players, distribute around the board using angles
            var interiorHexes = board.InteriorHexes.ToList();
            var positions = new List<HexCoord>();

            // Calculate the center of the board (average position)
            float centerCol = 0f;
            float centerRow = 0f;
            foreach (var hex in interiorHexes)
            {
                centerCol += hex.Column;
                centerRow += hex.Row;
            }
            centerCol /= interiorHexes.Count;
            centerRow /= interiorHexes.Count;

            // Calculate angle and distance from center for each hex
            var hexData = new List<HexAngleData>();
            foreach (var hex in interiorHexes)
            {
                float dCol = hex.Column - centerCol;
                float dRow = hex.Row - centerRow;
                double angle = Math.Atan2(dRow, dCol);  // Angle from center
                double distance = Math.Sqrt(dCol * dCol + dRow * dRow);  // Distance from center
                hexData.Add(new HexAngleData(hex, angle, distance));
            }

            // Each player gets 2 glyphlings in their "sector" of the board
            // Sectors are evenly distributed around the circle
            for (int p = 0; p < playerCount; p++)
            {
                // Calculate target angles for this player's glyphlings
                double angle1 = (2 * Math.PI * p / playerCount) - Math.PI;  // Main angle
                double angle2 = angle1 + (Math.PI / playerCount / 2);        // Slightly offset

                // Find best hex near each angle
                var pos1 = FindBestHexNearAngle(hexData, angle1, positions);
                positions.Add(pos1);

                var pos2 = FindBestHexNearAngle(hexData, angle2, positions);
                positions.Add(pos2);
            }

            return positions;
        }

        /// <summary>
        /// Helper struct for position calculations.
        /// Stores a hex with its angle and distance from board center.
        /// </summary>
        private struct HexAngleData
        {
            public HexCoord Hex;
            public double Angle;     // Angle from center in radians
            public double Distance;  // Distance from center

            public HexAngleData(HexCoord hex, double angle, double distance)
            {
                Hex = hex;
                Angle = angle;
                Distance = distance;
            }
        }

        /// <summary>
        /// Finds the best hex near a target angle that isn't already taken.
        /// Prefers hexes at moderate distance from center (not too close, not too far).
        /// </summary>
        private static HexCoord FindBestHexNearAngle(
            List<HexAngleData> hexData,
            double targetAngle,
            List<HexCoord> takenPositions)
        {
            // Normalize target angle to standard range
            targetAngle = NormalizeAngle(targetAngle);

            HexCoord bestHex = hexData[0].Hex;
            double bestScore = double.MaxValue;

            foreach (var data in hexData)
            {
                // Skip already-used positions
                if (takenPositions.Contains(data.Hex))
                    continue;

                // Calculate how "good" this hex is for the target angle
                double angleDiff = Math.Abs(NormalizeAngle(data.Angle - targetAngle));

                // Score: lower is better
                // - Strongly prefer matching angle (multiply by 2)
                // - Prefer moderate distance from center (ideal = ~3 units)
                double score = angleDiff * 2 + Math.Abs(data.Distance - 3);

                if (score < bestScore)
                {
                    bestScore = score;
                    bestHex = data.Hex;
                }
            }

            return bestHex;
        }

        /// <summary>
        /// Normalizes an angle to the range [-PI, PI].
        /// </summary>
        private static double NormalizeAngle(double angle)
        {
            while (angle > Math.PI) angle -= 2 * Math.PI;
            while (angle < -Math.PI) angle += 2 * Math.PI;
            return angle;
        }

        // =====================================================================
        // TILE DRAWING
        // =====================================================================

        /// <summary>
        /// Deals initial hands to all players (8 tiles each).
        /// </summary>
        private static void DealInitialHands(GameState state)
        {
            // Deal one tile at a time to each player, 8 rounds
            for (int i = 0; i < HandSize; i++)
            {
                foreach (var player in state.ActivePlayers)
                {
                    DrawTile(state, player);
                }
            }
        }

        /// <summary>
        /// Draws a tile from the bag and adds it to a player's hand.
        /// Returns false if the bag is empty.
        /// </summary>
        public static bool DrawTile(GameState state, Player player)
        {
            if (state.TileBag.Count == 0)
                return false;  // Bag is empty

            // Take from end of bag (most efficient)
            char tile = state.TileBag[state.TileBag.Count - 1];
            state.TileBag.RemoveAt(state.TileBag.Count - 1);
            state.Hands[player].Add(tile);
            return true;
        }

        // =====================================================================
        // MOVEMENT VALIDATION
        // =====================================================================
        // A glyphling moves in a straight line (leyline) until blocked.
        // Blocked by: edge of board, any tile, any glyphling.
        // =====================================================================

        /// <summary>
        /// Gets all valid move destinations for a glyphling.
        /// Returns empty list if glyphling isn't placed yet.
        /// </summary>
        public static List<HexCoord> GetValidMoves(GameState state, Glyphling glyphling)
        {
            var validMoves = new List<HexCoord>();

            // Can't move if not on the board yet
            if (!glyphling.IsPlaced)
                return validMoves;

            // Check all 6 directions
            for (int dir = 0; dir < 6; dir++)
            {
                var current = glyphling.Position.Value;

                // Keep going in this direction until blocked
                while (true)
                {
                    current = current.GetNeighbor(dir);

                    // BLOCKED: Fell off the board
                    if (!state.Board.IsBoardHex(current))
                        break;

                    // BLOCKED: Hit a tile (any tile blocks movement)
                    if (state.HasTile(current))
                        break;

                    // BLOCKED: Hit another glyphling (but not self)
                    var glyphlingAtPos = state.GetGlyphlingAt(current);
                    if (glyphlingAtPos != null && glyphlingAtPos != glyphling)
                        break;

                    // Not blocked - this is a valid destination
                    validMoves.Add(current);
                }
            }

            return validMoves;
        }

        // =====================================================================
        // CASTING VALIDATION
        // =====================================================================
        // A glyphling casts (places a tile) along a leyline.
        // CAN cast through your own tiles and glyphlings.
        // BLOCKED by opponent's tiles and glyphlings.
        // Can only cast onto EMPTY hexes.
        // =====================================================================

        /// <summary>
        /// Gets all valid positions where this glyphling can cast (place) a tile.
        /// Must be along a leyline, empty, and not blocked by opponents.
        /// </summary>
        public static List<HexCoord> GetValidCastPositions(GameState state, Glyphling glyphling)
        {
            var validCasts = new List<HexCoord>();

            // Can't cast if not on the board
            if (!glyphling.IsPlaced)
                return validCasts;

            // Check all 6 directions
            for (int dir = 0; dir < 6; dir++)
            {
                var current = glyphling.Position.Value;

                // Keep going in this direction
                while (true)
                {
                    current = current.GetNeighbor(dir);

                    // BLOCKED: Fell off the board
                    if (!state.Board.IsBoardHex(current))
                        break;

                    // Check for tiles
                    if (state.HasTile(current))
                    {
                        var tile = state.Tiles[current];
                        if (tile.Owner != glyphling.Owner)
                        {
                            // BLOCKED: Opponent's tile blocks completely
                            break;
                        }
                        // Own tile: can cast THROUGH it, but not ON it
                        continue;
                    }

                    // Check for glyphlings
                    var glyphlingAtPos = state.GetGlyphlingAt(current);
                    if (glyphlingAtPos != null)
                    {
                        if (glyphlingAtPos.Owner != glyphling.Owner)
                        {
                            // BLOCKED: Opponent's glyphling blocks completely
                            break;
                        }
                        // Own glyphling: can cast THROUGH it, but not ON it
                        continue;
                    }

                    // Empty hex along leyline - valid cast position!
                    validCasts.Add(current);
                }
            }

            return validCasts;
        }

        // =====================================================================
        // DRAFT PHASE
        // =====================================================================
        // During draft, players take turns placing glyphlings.
        // Valid placements: interior hexes, not adjacent to any placed glyphling.
        // =====================================================================

        /// <summary>
        /// Gets valid positions where a glyphling can be placed during draft.
        /// Must be interior hex (not on edge) and not adjacent to any placed glyphling.
        /// </summary>
        public static List<HexCoord> GetValidDraftPlacements(GameState state)
        {
            var validPlacements = new List<HexCoord>();

            // Only consider interior hexes (not on the edge)
            foreach (var hex in state.Board.InteriorHexes)
            {
                // Skip if there's already a glyphling here
                if (state.HasGlyphling(hex))
                    continue;

                // Check all neighbors - can't be adjacent to any glyphling
                bool adjacentToGlyphling = false;
                foreach (var neighbor in hex.GetAllNeighbors())
                {
                    if (state.HasGlyphling(neighbor))
                    {
                        adjacentToGlyphling = true;
                        break;
                    }
                }

                // If not adjacent to any glyphling, it's valid
                if (!adjacentToGlyphling)
                {
                    validPlacements.Add(hex);
                }
            }

            return validPlacements;
        }

        /// <summary>
        /// Places a glyphling on the board during draft phase.
        /// Automatically advances to next drafter, and completes draft when all placed.
        /// </summary>
        /// <param name="state">Current game state</param>
        /// <param name="position">Where to place the glyphling</param>
        /// <returns>True if placement succeeded</returns>
        public static bool PlaceDraftGlyphling(GameState state, HexCoord position)
        {
            // Only works during draft phase
            if (state.Phase != GamePhase.Draft)
                return false;

            // Validate the position
            var validPlacements = GetValidDraftPlacements(state);
            if (!validPlacements.Contains(position))
                return false;

            // Find the next unplaced glyphling for whoever's turn it is
            var glyphling = state.GetNextUnplacedGlyphling(state.CurrentDrafter);
            if (glyphling == null)
                return false;  // Shouldn't happen if draft logic is correct

            // Place the glyphling!
            glyphling.Position = position;

            // Advance to next pick
            state.DraftPickNumber++;

            // Check if everyone has placed all their glyphlings
            if (state.AllGlyphlingsPlaced)
            {
                CompleteDraft(state);
            }

            return true;
        }

        /// <summary>
        /// Called when draft phase ends. Deals hands and starts play phase.
        /// </summary>
        private static void CompleteDraft(GameState state)
        {
            DealInitialHands(state);                // Now deal the hands
            state.Phase = GamePhase.Play;           // Switch to play phase
            state.CurrentPlayer = Player.Yellow;   // Yellow always starts
        }

        // =====================================================================
        // MOVE EXECUTION
        // =====================================================================

        /// <summary>
        /// Executes a complete move: move glyphling, place tile, draw new tile.
        /// Validates everything before executing. Does NOT score words or end turn.
        /// </summary>
        /// <param name="state">Game state to modify</param>
        /// <param name="glyphling">Which glyphling to move</param>
        /// <param name="destination">Where to move it</param>
        /// <param name="castPosition">Where to place the tile</param>
        /// <param name="letter">Which letter to place</param>
        /// <returns>True if move was valid and executed</returns>
        public static bool ExecuteMove(GameState state, Glyphling glyphling,
            HexCoord destination, HexCoord castPosition, char letter)
        {
            // Must be this player's glyphling
            if (glyphling.Owner != state.CurrentPlayer)
                return false;

            // Validate movement
            var validMoves = GetValidMoves(state, glyphling);
            if (!validMoves.Contains(destination))
                return false;

            // Move the glyphling
            glyphling.Position = destination;

            // Validate cast position (from new location)
            var validCasts = GetValidCastPositions(state, glyphling);
            if (!validCasts.Contains(castPosition))
                return false;

            // Validate player has this letter
            if (!state.Hands[state.CurrentPlayer].Contains(letter))
                return false;

            // Execute the cast: remove from hand, place on board
            state.Hands[state.CurrentPlayer].Remove(letter);
            state.Tiles[castPosition] = new Tile(letter, state.CurrentPlayer, castPosition);

            // Draw a new tile to replace the one played
            DrawTile(state, state.CurrentPlayer);

            return true;
        }

        // =====================================================================
        // TURN MANAGEMENT
        // =====================================================================

        /// <summary>
        /// Ends the current player's turn and switches to the next player.
        /// Increments turn number when wrapping back to first player.
        /// </summary>
        public static void EndTurn(GameState state)
        {
            // Calculate next player (wrap around based on player count)
            int currentIndex = (int)state.CurrentPlayer;
            int nextIndex = (currentIndex + 1) % state.PlayerCount;
            state.CurrentPlayer = (Player)nextIndex;

            // Increment turn number when we complete a round (back to Yellow)
            if (nextIndex == 0)
                state.TurnNumber++;
        }
    }
}
