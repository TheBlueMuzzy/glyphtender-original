// =============================================================================
// WordScorer.cs - Dictionary and Word Scoring
// =============================================================================
// This file handles everything related to words:
// - Loading the dictionary from a file
// - Checking if a word is valid
// - Finding words on the board (along leylines)
// - Calculating points for words
//
// HOW WORDS ARE FOUND:
// Words can only form along leylines (straight lines in 6 directions).
// When a tile is placed, we check all leylines passing through it.
// A word must include the newly placed tile to score.
//
// SCORING RULES:
// - Base: 1 point per letter in the word
// - Bonus: +1 point for each letter tile owned by the scoring player
// - Example: "CAT" where player owns C and T = 3 (base) + 2 (bonus) = 5 points
//
// SUBWORD RULE:
// If "CAT" and "CATS" are both valid and overlap, only "CATS" scores.
// We never score a word that's entirely contained within a larger valid word.
// =============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace Glyphtender.Core
{
    /// <summary>
    /// Handles dictionary lookup, word detection on the board, and scoring.
    /// Create one instance at game start, load dictionary, then use for all word checks.
    /// </summary>
    public class WordScorer
    {
        // =====================================================================
        // DICTIONARY STORAGE
        // =====================================================================

        /// <summary>
        /// All valid words (uppercase). Uses HashSet for O(1) lookup.
        /// </summary>
        private readonly HashSet<string> _dictionary;

        /// <summary>
        /// Word frequency scores (Zipf scale). Used by AI for word rarity.
        /// Higher = more common. Range roughly 1-7.
        /// </summary>
        private readonly Dictionary<string, float> _wordFrequencies;

        // =====================================================================
        // SETTINGS
        // =====================================================================

        /// <summary>
        /// Minimum letters for a valid word (2 or 3).
        /// Set this based on game settings before the game starts.
        /// </summary>
        public int MinimumWordLength { get; set; } = 2;

        /// <summary>
        /// How many words are in the dictionary.
        /// </summary>
        public int WordCount => _dictionary.Count;

        // =====================================================================
        // CONSTRUCTOR
        // =====================================================================

        public WordScorer()
        {
            // Case-insensitive comparison so "CAT" == "cat" == "Cat"
            _dictionary = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _wordFrequencies = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        }

        // =====================================================================
        // DICTIONARY LOADING
        // =====================================================================

        /// <summary>
        /// Loads the dictionary from CSV lines.
        /// Expected format: WORD,ZIPF_SCORE (score is optional)
        /// Example: "CAT,5.2" or just "CAT"
        /// </summary>
        public void LoadDictionary(IEnumerable<string> lines)
        {
            _dictionary.Clear();
            _wordFrequencies.Clear();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                // Parse CSV: WORD,SCORE
                var parts = line.Split(',');
                string word = parts[0].Trim().ToUpperInvariant();

                // Load all words 2+ letters into dictionary
                // (MinimumWordLength filtering happens at lookup time)
                if (word.Length >= 2)
                {
                    _dictionary.Add(word);

                    // Parse frequency score if present
                    if (parts.Length > 1 && float.TryParse(parts[1], out float score))
                    {
                        _wordFrequencies[word] = score;
                    }
                    else
                    {
                        _wordFrequencies[word] = 0f; // Unknown frequency
                    }
                }
            }
        }

        // =====================================================================
        // WORD VALIDATION
        // =====================================================================

        /// <summary>
        /// Checks if a word is valid (in dictionary AND meets minimum length).
        /// Case-insensitive: "cat", "CAT", "Cat" all work.
        /// </summary>
        public bool IsValidWord(string word)
        {
            string upper = word.ToUpperInvariant();
            return upper.Length >= MinimumWordLength && _dictionary.Contains(upper);
        }

        /// <summary>
        /// Gets the Zipf frequency score for a word.
        /// Higher = more common word. Returns 0 if not found.
        /// Used by AI to decide if it should use obscure words.
        /// </summary>
        public float GetWordFrequency(string word)
        {
            string upper = word.ToUpperInvariant();
            return _wordFrequencies.TryGetValue(upper, out float score) ? score : 0f;
        }

        /// <summary>
        /// Checks if a word is "common enough" for an AI's verbosity setting.
        /// Low verbosity = only common words. High verbosity = use anything.
        /// </summary>
        public bool IsWordAllowedForVerbosity(string word, float verbosity)
        {
            float minFreq = GetMinFrequencyForVerbosity(verbosity);
            float wordFreq = GetWordFrequency(word);
            return wordFreq >= minFreq;
        }

        /// <summary>
        /// Converts AI verbosity trait (1-10) to minimum Zipf score.
        /// </summary>
        public static float GetMinFrequencyForVerbosity(float verbosity)
        {
            // Verbosity 1-3: Only very common words (Zipf >= 5.0, like "the", "cat")
            // Verbosity 4-6: Common words (Zipf >= 4.0, like "tree", "happy")
            // Verbosity 7-9: Include uncommon (Zipf >= 3.0, like "azure", "quaff")
            // Verbosity 10: Full dictionary - use anything

            if (verbosity >= 10) return 0f;      // No filter
            if (verbosity >= 7) return 3.0f;     // Uncommon OK
            if (verbosity >= 4) return 4.0f;     // Common words
            return 5.0f;                          // Very common only
        }

        // =====================================================================
        // SCORING
        // =====================================================================

        /// <summary>
        /// Calculates points for a word based on game rules.
        ///
        /// Formula: (word length) + (number of tiles owned by scoring player)
        ///
        /// Example: "CATS" where player owns C, A, S (3 tiles)
        /// Score = 4 (length) + 3 (ownership) = 7 points
        /// </summary>
        /// <param name="word">The word spelled</param>
        /// <param name="positions">Board positions of each letter</param>
        /// <param name="state">Game state (to check tile ownership)</param>
        /// <param name="scoringPlayer">Who played the word</param>
        public static int ScoreWordForPlayer(string word, List<HexCoord> positions, GameState state, Player scoringPlayer)
        {
            // Base score: 1 point per letter
            int score = word.Length;

            // Ownership bonus: +1 for each tile the player owns
            foreach (var pos in positions)
            {
                if (state.Tiles.TryGetValue(pos, out Tile tile))
                {
                    if (tile.Owner == scoringPlayer)
                    {
                        score += 1;
                    }
                }
            }

            return score;
        }

        // =====================================================================
        // FINDING WORDS ON THE BOARD
        // =====================================================================

        /// <summary>
        /// Finds ALL valid words currently on the board.
        /// Scans every leyline for continuous letter sequences.
        /// Used at game end or for analysis.
        /// </summary>
        public List<WordResult> FindAllWords(GameState state)
        {
            var results = new List<WordResult>();
            var checkedLines = new HashSet<string>();  // Avoid checking same line twice

            // Check from each tile on the board
            foreach (var pos in state.Tiles.Keys)
            {
                // Check all 6 directions
                for (int dir = 0; dir < 6; dir++)
                {
                    // Extract the continuous line of letters in this direction
                    var word = ExtractWord(state, pos, dir);

                    if (word.Letters.Length >= MinimumWordLength)
                    {
                        // Create unique key to avoid duplicates
                        // (same line can be found starting from different tiles)
                        string key = $"{word.Positions[0]}-{dir}";

                        if (!checkedLines.Contains(key))
                        {
                            checkedLines.Add(key);

                            if (IsValidWord(word.Letters))
                            {
                                results.Add(word);
                            }
                        }
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Extracts a continuous line of letters from a starting point.
        /// Goes backwards first to find the true start, then collects all letters.
        /// </summary>
        private WordResult ExtractWord(GameState state, HexCoord start, int direction)
        {
            var positions = new List<HexCoord>();
            var letters = new List<char>();

            // STEP 1: Find the real start of this line
            // We might have started in the middle, so go backwards first
            var realStart = start;
            int oppositeDir = (direction + 3) % 6;  // Opposite direction

            while (true)
            {
                var prev = realStart.GetNeighbor(oppositeDir);
                if (state.Board.IsBoardHex(prev) && state.HasTile(prev))
                {
                    realStart = prev;  // Keep going backwards
                }
                else
                {
                    break;  // Found the start
                }
            }

            // STEP 2: Collect all letters going forward from true start
            var current = realStart;
            while (state.Board.IsBoardHex(current) && state.HasTile(current))
            {
                positions.Add(current);
                letters.Add(state.Tiles[current].Letter);
                current = current.GetNeighbor(direction);
            }

            return new WordResult
            {
                Letters = new string(letters.ToArray()),
                Positions = positions,
                Direction = direction
            };
        }

        // =====================================================================
        // FINDING NEW WORDS FROM A PLACED TILE
        // =====================================================================

        /// <summary>
        /// Finds all words formed by placing a tile at a position.
        /// Used for move preview and scoring after a turn.
        ///
        /// Only finds words that INCLUDE the placed tile.
        /// Searches all 3 leylines passing through the position.
        /// Filters out subwords (if CAT and CATS both valid, only CATS counts).
        /// </summary>
        /// <param name="state">Current game state</param>
        /// <param name="position">Where the tile is being placed</param>
        /// <param name="letter">What letter is being placed</param>
        public List<WordResult> FindWordsAt(GameState state, HexCoord position, char letter)
        {
            var results = new List<WordResult>();
            var foundWords = new HashSet<string>();  // Track unique words by position

            // Temporarily add the tile to check words
            bool hadTile = state.Tiles.ContainsKey(position);
            Tile oldTile = hadTile ? state.Tiles[position] : null;
            state.Tiles[position] = new Tile(letter, state.CurrentPlayer, position);

            // Check 3 directions (0, 1, 2) - directions 3, 4, 5 are just the opposites
            // Each direction gives us one leyline passing through the placed tile
            for (int dir = 0; dir < 3; dir++)
            {
                // Get the full line of letters through this position
                var fullLine = ExtractWord(state, position, dir);

                if (fullLine.Letters.Length >= MinimumWordLength)
                {
                    // Find all valid words within this line that include the placed tile
                    var wordsInLine = FindWordsInLine(fullLine.Letters, fullLine.Positions, position);

                    foreach (var word in wordsInLine)
                    {
                        // Create unique key using start AND end position
                        // (prevents counting the same word twice)
                        var startPos = word.Positions[0];
                        var endPos = word.Positions[word.Positions.Count - 1];
                        string wordKey = $"{word.Letters}_{startPos.Column},{startPos.Row}_{endPos.Column},{endPos.Row}";

                        if (!foundWords.Contains(wordKey))
                        {
                            foundWords.Add(wordKey);
                            results.Add(word);
                        }
                    }
                }
            }

            // IMPORTANT: Restore original state (undo temporary tile)
            if (hadTile)
            {
                state.Tiles[position] = oldTile;
            }
            else
            {
                state.Tiles.Remove(position);
            }

            return results;
        }

        /// <summary>
        /// Finds all valid words within a line of letters.
        /// Only counts words that include the placed tile.
        /// Filters out subwords (CAT doesn't count if CATS is also valid).
        /// </summary>
        private List<WordResult> FindWordsInLine(string letters, List<HexCoord> positions, HexCoord placedPosition)
        {
            var allWords = new List<WordResult>();

            // Find where the placed tile is in this line
            int placedIndex = positions.IndexOf(placedPosition);
            if (placedIndex < 0) return allWords;  // Placed tile not in this line?

            // Check all substrings that INCLUDE the placed position
            // start: can be anywhere from 0 to placedIndex
            // end: can be anywhere from placedIndex to end of line
            for (int start = 0; start <= placedIndex; start++)
            {
                for (int end = placedIndex; end < letters.Length; end++)
                {
                    int length = end - start + 1;

                    if (length >= MinimumWordLength)
                    {
                        string substring = letters.Substring(start, length);

                        if (IsValidWord(substring))
                        {
                            var wordPositions = positions.GetRange(start, length);
                            allWords.Add(new WordResult
                            {
                                Letters = substring,
                                Positions = wordPositions,
                                Direction = -1  // Not relevant for scoring
                            });
                        }
                    }
                }
            }

            // FILTER: Remove subwords
            // If "CAT" is entirely contained within "CATS", don't count "CAT"
            var finalWords = new List<WordResult>();

            foreach (var word in allWords)
            {
                bool isSubwordOfAnother = false;

                foreach (var otherWord in allWords)
                {
                    if (word == otherWord) continue;

                    // Only check if other word is longer (can't be subword of shorter)
                    if (otherWord.Letters.Length > word.Letters.Length)
                    {
                        // Get position ranges
                        int wordStart = positions.IndexOf(word.Positions[0]);
                        int wordEnd = positions.IndexOf(word.Positions[word.Positions.Count - 1]);
                        int otherStart = positions.IndexOf(otherWord.Positions[0]);
                        int otherEnd = positions.IndexOf(otherWord.Positions[otherWord.Positions.Count - 1]);

                        // Word is a subword if entirely contained in other's range
                        if (wordStart >= otherStart && wordEnd <= otherEnd)
                        {
                            isSubwordOfAnother = true;
                            break;
                        }
                    }
                }

                // Only keep words that aren't subwords of something longer
                if (!isSubwordOfAnother)
                {
                    finalWords.Add(word);
                }
            }

            return finalWords;
        }
    }

    // =========================================================================
    // WORD RESULT CLASS
    // =========================================================================

    /// <summary>
    /// Result of finding a word on the board.
    /// Contains the letters, their positions, and the direction.
    /// </summary>
    public class WordResult
    {
        /// <summary>The word spelled (e.g., "CAT").</summary>
        public string Letters { get; set; }

        /// <summary>Board positions of each letter in order.</summary>
        public List<HexCoord> Positions { get; set; }

        /// <summary>Direction of the word (0-5), or -1 if not relevant.</summary>
        public int Direction { get; set; }
    }
}
