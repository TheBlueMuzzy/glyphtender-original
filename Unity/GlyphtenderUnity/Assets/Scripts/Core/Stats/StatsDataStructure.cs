// =============================================================================
// StatsDataStructure.cs - Data Classes for Game Recording
// =============================================================================
// This file contains the data structures used to record game events.
// These are serializable for saving/loading game history.
//
// CLASSES:
// - WordScored: A word that was formed and scored
// - TangleEvent: When a glyphling got trapped
// - MoveRecord: Complete record of a single turn
// - PlayerInfo: Who is playing (human or AI)
// - GameResult: Final scores and winner
//
// USAGE:
// These are pure data classes - they hold information but don't compute it.
// GameStatsCalculator uses these to derive statistics.
// GameHistory uses these to store the complete game log.
// =============================================================================

using System;
using System.Collections.Generic;

namespace Glyphtender.Core.Stats
{
    // =========================================================================
    // WORD SCORED - Record of a word formed during play
    // =========================================================================

    /// <summary>
    /// A word that was scored during a turn.
    /// Records both the word and how points were calculated.
    /// </summary>
    [Serializable]
    public class WordScored
    {
        public string Word;
        public int LengthPoints;             // Points from word length
        public int OwnershipPoints;          // Points from owned tiles
        public int TotalPoints;              // LengthPoints + OwnershipPoints
        public List<HexCoord> Positions;     // Where the word is on board
        public int Direction;                // Leyline direction (0-5)

        // Investment tracking
        public int OwnTilesInWord;           // How many of YOUR tiles are in this word
        public int TotalTilesInWord;         // Total tiles in this word (word length)

        public WordScored()
        {
            Positions = new List<HexCoord>();
        }
    }

    // =========================================================================
    // TANGLE EVENT - When a glyphling got trapped
    // =========================================================================

    /// <summary>
    /// Records a tangle event.
    /// A tangle occurs when a glyphling has no valid moves.
    /// </summary>
    [Serializable]
    public class TangleEvent
    {
        public Player TangledPlayer;         // Whose glyphling got tangled
        public int GlyphlingIndex;           // Which glyphling (0 or 1)
        public bool IsSelfTangle;            // Did they tangle themselves?
        public HexCoord Position;            // Where the tangle occurred
    }

    // =========================================================================
    // MOVE RECORD - Complete record of a single turn
    // =========================================================================

    /// <summary>
    /// Records a single move. Contains enough data to reconstruct board state
    /// or replay the game.
    /// </summary>
    [Serializable]
    public class MoveRecord
    {
        // Identity
        public int TurnNumber;
        public Player Player;

        // The Move
        public int GlyphlingIndex;           // Which glyphling (0 or 1)
        public HexCoord FromPosition;        // Where glyphling started
        public HexCoord ToPosition;          // Where glyphling moved to
        public HexCoord CastPosition;        // Where tile was placed
        public char Letter;                  // Letter that was cast

        // Results
        public List<WordScored> WordsFormed; // Words created this turn
        public int PointsEarned;             // Total points this turn
        public bool EnteredCycleMode;        // Did this trigger cycle mode?
        public int TilesCycled;              // How many tiles discarded (0 if no cycle)

        // Blocking behavior detection
        public bool CastOnOpponentLeyline;   // Was cast position on opponent's leyline?
        public bool MovedOntoOpponentLeyline;// Did glyphling move onto opponent's leyline?

        // Tangle events
        public List<TangleEvent> TangleEvents; // Any tangles caused this turn

        // Timestamp (for async play timeout tracking)
        public long TimestampUtc;            // Unix timestamp in milliseconds

        public MoveRecord()
        {
            WordsFormed = new List<WordScored>();
            TangleEvents = new List<TangleEvent>();
        }
    }

    // =========================================================================
    // PLAYER INFO - Who is playing
    // =========================================================================

    /// <summary>
    /// Player identification for a game.
    /// Tracks whether player is human or AI, and AI personality if applicable.
    /// </summary>
    [Serializable]
    public class PlayerInfo
    {
        public string PlayerId;              // Account ID (or "AI_{personality}" for AI)
        public string DisplayName;           // Shown in UI
        public bool IsAI;
        public string AIPersonality;         // Only if IsAI (e.g., "Tactician", "Builder")

        public PlayerInfo() { }

        public PlayerInfo(string playerId, string displayName, bool isAI = false, string aiPersonality = null)
        {
            PlayerId = playerId;
            DisplayName = displayName;
            IsAI = isAI;
            AIPersonality = aiPersonality;
        }

        /// <summary>
        /// Creates a PlayerInfo for an AI opponent.
        /// </summary>
        public static PlayerInfo CreateAI(string personality)
        {
            return new PlayerInfo(
                $"AI_{personality}",
                personality,
                isAI: true,
                aiPersonality: personality
            );
        }

        /// <summary>
        /// Creates a PlayerInfo for a local human player.
        /// </summary>
        public static PlayerInfo CreateLocalPlayer(string displayName = "Player")
        {
            return new PlayerInfo(
                $"LOCAL_{Guid.NewGuid():N}",
                displayName,
                isAI: false
            );
        }
    }

    // =========================================================================
    // GAME RESULT - Final scores and winner
    // =========================================================================

    /// <summary>
    /// Final game result.
    /// Includes scores, tangle bonuses, and forfeit information.
    /// </summary>
    [Serializable]
    public class GameResult
    {
        public Player? Winner;               // Yellow, Blue, or null for tie
        public int YellowFinalScore;
        public int BlueFinalScore;
        public int YellowTanglePoints;       // End-game tangle bonus
        public int BlueTanglePoints;
        public int TotalTurns;
        public bool WasForfeited;            // Disconnection timeout
        public Player? ForfeitedBy;          // Who forfeited (if applicable)
    }
}