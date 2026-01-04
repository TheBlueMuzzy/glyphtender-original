// =============================================================================
// TangleChecker.cs - Trapped Glyphling Detection
// =============================================================================
// A "tangle" occurs when a glyphling has no valid moves (completely blocked).
// This is a strategic element - you can try to trap your opponent's glyphlings.
//
// TANGLE RULES:
// - A glyphling is tangled if it has zero valid moves
// - When tangled, the OPPONENT scores bonus points
// - Points = 3 per adjacent piece (tiles or glyphlings) owned by opponent
// - Game ends when ANY 2 glyphlings are tangled
//
// EXAMPLE:
// If Yellow's glyphling is trapped, and Blue has 2 tiles and 1 glyphling
// adjacent to it, Blue scores: 3 + 3 + 3 = 9 bonus points.
//
// STRATEGY:
// - Trapping an opponent is powerful (9+ point swing possible)
// - Don't get your own glyphlings trapped!
// - The AI considers tangle risk when evaluating moves
// =============================================================================

using System.Collections.Generic;

namespace Glyphtender.Core
{
    /// <summary>
    /// Static class for detecting tangled (trapped) glyphlings.
    /// A tangled glyphling cannot move and awards points to opponents.
    /// </summary>
    public static class TangleChecker
    {
        // =====================================================================
        // CONSTANTS
        // =====================================================================

        /// <summary>
        /// Points awarded for each adjacent piece to a tangled glyphling.
        /// If you have 2 tiles adjacent to trapped enemy = 6 points.
        /// </summary>
        public const int TanglePointsPerAdjacent = 3;

        // =====================================================================
        // TANGLE DETECTION
        // =====================================================================

        /// <summary>
        /// Checks if a specific glyphling is tangled (has no valid moves).
        /// </summary>
        /// <param name="state">Current game state</param>
        /// <param name="glyphling">The glyphling to check</param>
        /// <returns>True if glyphling cannot move in any direction</returns>
        public static bool IsTangled(GameState state, Glyphling glyphling)
        {
            // Unplaced glyphlings (during draft) can't be tangled
            if (!glyphling.IsPlaced)
                return false;

            // A glyphling is tangled if it has no valid moves
            var validMoves = GameRules.GetValidMoves(state, glyphling);
            return validMoves.Count == 0;
        }

        /// <summary>
        /// Gets all glyphlings that are currently tangled.
        /// Used for scoring and game-end detection.
        /// </summary>
        public static List<Glyphling> GetTangledGlyphlings(GameState state)
        {
            var tangled = new List<Glyphling>();

            foreach (var glyphling in state.Glyphlings)
            {
                if (IsTangled(state, glyphling))
                {
                    tangled.Add(glyphling);
                }
            }

            return tangled;
        }

        // =====================================================================
        // TANGLE SCORING
        // =====================================================================

        /// <summary>
        /// Calculates bonus points for tangling opponent glyphlings.
        ///
        /// For each tangled glyphling, check all 6 adjacent hexes.
        /// Any tile or glyphling belonging to an OPPONENT scores 3 points
        /// for that opponent.
        ///
        /// Example: Yellow's glyphling is tangled with 3 Blue tiles adjacent.
        /// Blue gets: 3 tiles × 3 points = 9 bonus points.
        /// </summary>
        /// <returns>Dictionary of player -> bonus points from tangles</returns>
        public static Dictionary<Player, int> CalculateTanglePoints(GameState state)
        {
            // Initialize all players to 0 points
            var points = new Dictionary<Player, int>();
            foreach (var player in state.ActivePlayers)
            {
                points[player] = 0;
            }

            // Get all tangled glyphlings
            var tangledGlyphlings = GetTangledGlyphlings(state);

            foreach (var tangled in tangledGlyphlings)
            {
                // Safety check (shouldn't happen, but defensive)
                if (!tangled.IsPlaced) continue;

                Player tangledOwner = tangled.Owner;

                // Check all 6 neighbors of the tangled glyphling
                foreach (var neighborCoord in tangled.Position.Value.GetAllNeighbors())
                {
                    // Skip if off the board
                    if (!state.Board.IsBoardHex(neighborCoord)) continue;

                    // Check for opponent's tiles
                    if (state.Tiles.TryGetValue(neighborCoord, out Tile tile))
                    {
                        // Only opponents get points (not the tangled player's own tiles)
                        if (tile.Owner != tangledOwner)
                        {
                            points[tile.Owner] += TanglePointsPerAdjacent;
                        }
                    }

                    // Check for opponent's glyphlings
                    var adjacentGlyphling = state.GetGlyphlingAt(neighborCoord);
                    if (adjacentGlyphling != null && adjacentGlyphling.Owner != tangledOwner)
                    {
                        points[adjacentGlyphling.Owner] += TanglePointsPerAdjacent;
                    }
                }
            }

            return points;
        }

        // =====================================================================
        // GAME END DETECTION
        // =====================================================================

        /// <summary>
        /// Checks if the game should end due to tangles.
        /// Game ends when 2 or more glyphlings are tangled.
        ///
        /// Note: This is just one way the game can end.
        /// The game also ends when a player can't make a valid move.
        /// </summary>
        public static bool ShouldEndGame(GameState state)
        {
            var tangled = GetTangledGlyphlings(state);
            return tangled.Count >= 2;
        }
    }
}
