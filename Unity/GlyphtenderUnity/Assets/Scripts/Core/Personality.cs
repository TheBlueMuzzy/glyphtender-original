// =============================================================================
// Personality.cs - AI Personality System
// =============================================================================
// This file defines how different AI personalities behave.
// Instead of one "optimal" AI, we have personalities with different play styles.
//
// KEY CONCEPT: TRAIT RANGES
// Each trait (like Aggression) isn't a fixed number - it's a RANGE.
// Every turn, the AI "rolls" within that range to get its effective value.
// This creates natural variation while staying true to the personality.
//
// Example: Bully has Aggression [8, 10]
// - Turn 1: might roll 9.2 (very aggressive)
// - Turn 2: might roll 8.1 (less aggressive, but still high)
// - A Scholar with Aggression [3, 5] would never reach 8+
//
// SITUATIONAL SHIFTS
// The ranges shift based on game state:
// - Behind in score? Aggression range shifts UP
// - Glyphling in danger? Protectiveness shifts UP
// - Bad hand? Greed shifts DOWN
// This makes the AI feel "alive" - reacting to the situation.
//
// TRAITS EXPLAINED (scale 1-10):
// - Aggression: How much to prioritize attacking/blocking opponent
// - Greed: How important is maximizing score vs other goals
// - Protectiveness: How much to keep own glyphlings safe
// - Patience: Willingness to wait for better opportunities
// - Spite: Willingness to hurt opponent even at own cost
// - Positional: Value of board control and mobility
// - Cleverness: Preference for multi-word combinations
// - Verbosity: Preference for longer/rarer words
// - Opportunism: Jump on unexpected opportunities
// - RiskTolerance: Accept variance for higher potential
// - TrapFocus: Priority on trapping opponent's glyphlings
// - DenialFocus: Priority on blocking opponent's word options
// - SetupFocus: Priority on creating future scoring opportunities
// =============================================================================

using System;

namespace Glyphtender.Core
{
    // =========================================================================
    // DIFFICULTY LEVELS
    // =========================================================================

    /// <summary>
    /// AI difficulty affects how consistently and optimally it plays.
    /// - Apprentice: Wider trait ranges, shifted toward weaker play
    /// - FirstClass: Normal difficulty (baseline)
    /// - Archmage: Tighter ranges, shifted toward optimal play
    /// </summary>
    public enum AIDifficulty
    {
        Apprentice,  // Easy - more random, worse on average
        FirstClass,  // Medium - the baseline experience
        Archmage     // Hard - more consistent, better on average
    }

    // =========================================================================
    // TRAIT RANGE CLASS
    // =========================================================================

    /// <summary>
    /// A range of values for a single trait.
    /// Each turn, the AI rolls within this range.
    /// The range can shift based on game situation.
    /// </summary>
    public class TraitRange
    {
        /// <summary>Minimum possible value when rolling.</summary>
        public float Min { get; set; }

        /// <summary>Maximum possible value when rolling.</summary>
        public float Max { get; set; }

        public TraitRange(float min, float max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>
        /// Creates a copy of this range (for shifting without modifying original).
        /// </summary>
        public TraitRange Clone()
        {
            return new TraitRange(Min, Max);
        }

        /// <summary>
        /// Shifts both min and max by an amount.
        /// Used when game situation affects the whole range.
        /// Example: Behind in score → shift Aggression range up
        /// </summary>
        public void Shift(float amount)
        {
            Min = Clamp(Min + amount, AIConstants.TraitMin, AIConstants.TraitMax);
            Max = Clamp(Max + amount, AIConstants.TraitMin, AIConstants.TraitMax);

            // Ensure min is still <= max after shifting
            if (Min > Max)
            {
                float temp = Min;
                Min = Max;
                Max = temp;
            }
        }

        /// <summary>
        /// Shifts only the minimum (floor).
        /// Raises the guaranteed minimum behavior.
        /// </summary>
        public void ShiftMin(float amount)
        {
            Min = Clamp(Min + amount, AIConstants.TraitMin, AIConstants.TraitMax);
            if (Min > Max) Min = Max;
        }

        /// <summary>
        /// Shifts only the maximum (ceiling).
        /// Lowers the maximum possible behavior.
        /// </summary>
        public void ShiftMax(float amount)
        {
            Max = Clamp(Max + amount, AIConstants.TraitMin, AIConstants.TraitMax);
            if (Max < Min) Max = Min;
        }

        /// <summary>
        /// Applies difficulty scaling.
        /// - Apprentice: Wider range, shifted toward lower values
        /// - Archmage: Tighter range, shifted toward higher values
        /// </summary>
        public void ApplyDifficulty(AIDifficulty difficulty)
        {
            float center = (Min + Max) / 2f;
            float halfRange = (Max - Min) / 2f;

            switch (difficulty)
            {
                case AIDifficulty.Apprentice:
                    // Wider range (more random) + shifted lower (worse average)
                    halfRange *= AIConstants.ApprenticeRangeMultiplier;
                    center += AIConstants.ApprenticeCenterShift;
                    break;
                case AIDifficulty.FirstClass:
                    // No change - this is the baseline
                    break;
                case AIDifficulty.Archmage:
                    // Tighter range (more consistent) + shifted higher (better average)
                    halfRange *= AIConstants.ArchmageRangeMultiplier;
                    center += AIConstants.ArchmageCenterShift;
                    break;
            }

            Min = Clamp(center - halfRange, AIConstants.TraitMin, AIConstants.TraitMax);
            Max = Clamp(center + halfRange, AIConstants.TraitMin, AIConstants.TraitMax);

            if (Min > Max)
            {
                float temp = Min;
                Min = Max;
                Max = temp;
            }
        }

        /// <summary>
        /// Rolls a random value within this range.
        /// Called at the start of each turn.
        /// </summary>
        public float Roll(Random random)
        {
            return Min + (float)random.NextDouble() * (Max - Min);
        }

        private float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public override string ToString()
        {
            return $"[{Min:F1}, {Max:F1}]";
        }
    }

    // =========================================================================
    // PERSONALITY TRAIT RANGES
    // =========================================================================

    /// <summary>
    /// The base personality - a collection of trait ranges.
    /// These ranges define who this AI is.
    /// They get shifted by game situation, but this is the baseline.
    /// </summary>
    public class PersonalityTraitRanges
    {
        // --- Combat Traits ---
        public TraitRange Aggression { get; set; }      // Attack/block opponent
        public TraitRange Protectiveness { get; set; }  // Keep own glyphlings safe
        public TraitRange Spite { get; set; }           // Hurt opponent even at own cost

        // --- Scoring Traits ---
        public TraitRange Greed { get; set; }           // Maximize score
        public TraitRange Verbosity { get; set; }       // Use longer/rarer words
        public TraitRange Cleverness { get; set; }      // Multi-word combinations

        // --- Tempo Traits ---
        public TraitRange Patience { get; set; }        // Wait for opportunities
        public TraitRange Opportunism { get; set; }     // Jump on chances
        public TraitRange RiskTolerance { get; set; }   // Accept variance

        // --- Strategic Traits ---
        public TraitRange Positional { get; set; }      // Board control priority
        public TraitRange TrapFocus { get; set; }       // Trapping priority
        public TraitRange DenialFocus { get; set; }     // Blocking priority
        public TraitRange SetupFocus { get; set; }      // Future setup priority

        public PersonalityTraitRanges()
        {
            // Default: balanced ranges centered on 5
            float min = AIConstants.DefaultTraitRangeMin;
            float max = AIConstants.DefaultTraitRangeMax;

            Aggression = new TraitRange(min, max);
            Greed = new TraitRange(min, max);
            Protectiveness = new TraitRange(min, max);
            Patience = new TraitRange(min, max);
            Spite = new TraitRange(min, max);
            Positional = new TraitRange(min, max);
            Cleverness = new TraitRange(min, max);
            Verbosity = new TraitRange(min, max);
            Opportunism = new TraitRange(min, max);
            RiskTolerance = new TraitRange(min, max);
            TrapFocus = new TraitRange(min, max);
            DenialFocus = new TraitRange(min, max);
            SetupFocus = new TraitRange(min, max);
        }

        /// <summary>
        /// Creates a deep copy (for shifting without affecting original).
        /// </summary>
        public PersonalityTraitRanges Clone()
        {
            return new PersonalityTraitRanges
            {
                Aggression = Aggression.Clone(),
                Greed = Greed.Clone(),
                Protectiveness = Protectiveness.Clone(),
                Patience = Patience.Clone(),
                Spite = Spite.Clone(),
                Positional = Positional.Clone(),
                Cleverness = Cleverness.Clone(),
                Verbosity = Verbosity.Clone(),
                Opportunism = Opportunism.Clone(),
                RiskTolerance = RiskTolerance.Clone(),
                TrapFocus = TrapFocus.Clone(),
                DenialFocus = DenialFocus.Clone(),
                SetupFocus = SetupFocus.Clone()
            };
        }

        /// <summary>
        /// Applies difficulty scaling to all traits.
        /// </summary>
        public void ApplyDifficulty(AIDifficulty difficulty)
        {
            Aggression.ApplyDifficulty(difficulty);
            Greed.ApplyDifficulty(difficulty);
            Protectiveness.ApplyDifficulty(difficulty);
            Patience.ApplyDifficulty(difficulty);
            Spite.ApplyDifficulty(difficulty);
            Positional.ApplyDifficulty(difficulty);
            Cleverness.ApplyDifficulty(difficulty);
            Verbosity.ApplyDifficulty(difficulty);
            Opportunism.ApplyDifficulty(difficulty);
            RiskTolerance.ApplyDifficulty(difficulty);
            TrapFocus.ApplyDifficulty(difficulty);
            DenialFocus.ApplyDifficulty(difficulty);
            SetupFocus.ApplyDifficulty(difficulty);
        }
    }

    // =========================================================================
    // EFFECTIVE TRAITS
    // =========================================================================

    /// <summary>
    /// The actual trait values for THIS turn.
    /// Rolled from the shifted ranges at turn start.
    /// These are the numbers used in move evaluation.
    /// </summary>
    public class EffectiveTraits
    {
        public float Aggression { get; set; }
        public float Greed { get; set; }
        public float Protectiveness { get; set; }
        public float Patience { get; set; }
        public float Spite { get; set; }
        public float Positional { get; set; }
        public float Cleverness { get; set; }
        public float Verbosity { get; set; }
        public float Opportunism { get; set; }
        public float RiskTolerance { get; set; }
        public float TrapFocus { get; set; }
        public float DenialFocus { get; set; }
        public float SetupFocus { get; set; }
    }

    // =========================================================================
    // SUB-TRAITS
    // =========================================================================

    /// <summary>
    /// Secondary traits that affect AI behavior patterns.
    /// These are fixed values (not ranges) that modify how the AI thinks.
    /// </summary>
    public class SubTraits
    {
        /// <summary>
        /// How many turns ahead to consider (1-2).
        /// Higher = smarter but slower.
        /// </summary>
        public int PlanningHorizon { get; set; } = 1;

        /// <summary>
        /// Willingness to abandon current plan for better option (0-1).
        /// Low = stubborn, high = reactive.
        /// </summary>
        public float Flexibility { get; set; } = 0.5f;

        /// <summary>
        /// How "good enough" a hand feels before cycling (0-1).
        /// High = satisfied easily, low = perfectionist about hand.
        /// </summary>
        public float HandOptimism { get; set; } = 0.5f;

        /// <summary>
        /// When to shift focus to tangle victory (0-1).
        /// High = recognizes endgame early, low = keeps word focus.
        /// </summary>
        public float EndgameAwareness { get; set; } = 0.5f;

        /// <summary>
        /// How much recent scoring trends affect behavior (0-1).
        /// High = rides hot streaks, low = steady.
        /// </summary>
        public float MomentumSensitivity { get; set; } = 0.5f;

        /// <summary>
        /// How AI reacts emotionally to opponent's good plays.
        /// -1 = demoralizes (plays worse), +1 = rallies (plays harder), 0 = stoic
        /// </summary>
        public float MoraleDirection { get; set; } = 0f;

        /// <summary>
        /// How strongly morale affects behavior (0-1).
        /// 0 = stoic (no effect), 1 = volatile (big mood swings)
        /// </summary>
        public float MoraleSensitivity { get; set; } = 0.5f;
    }

    // =========================================================================
    // PERSONALITY CLASS - The complete AI identity
    // =========================================================================

    /// <summary>
    /// A complete AI personality.
    /// Contains base traits, sub-traits, and can roll effective traits each turn.
    /// </summary>
    public class Personality
    {
        public string Name { get; private set; }
        public string Description { get; private set; }

        /// <summary>The baseline trait ranges (never modified during play).</summary>
        public PersonalityTraitRanges BaseRanges { get; private set; }

        /// <summary>Secondary behavioral traits.</summary>
        public SubTraits SubTraits { get; private set; }

        /// <summary>This turn's actual trait values (rolled from shifted ranges).</summary>
        public EffectiveTraits EffectiveTraits { get; private set; }

        private Random _random;

        public Personality(string name, string description, PersonalityTraitRanges ranges, SubTraits subTraits, int? seed = null)
        {
            Name = name;
            Description = description;
            BaseRanges = ranges;
            SubTraits = subTraits;
            EffectiveTraits = new EffectiveTraits();
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        // =====================================================================
        // MORALE SYSTEM
        // =====================================================================

        /// <summary>
        /// Gets the morale multiplier based on how well opponent did last turn.
        /// Big scores = bigger morale effect.
        /// </summary>
        private float GetMoraleMultiplier(int lastOpponentScore)
        {
            if (lastOpponentScore >= AIConstants.MoraleScoreAmplified)
                return AIConstants.MoraleMultiplierAmplified;
            if (lastOpponentScore >= AIConstants.MoraleScoreFull)
                return AIConstants.MoraleMultiplierFull;
            if (lastOpponentScore >= AIConstants.MoraleScoreMinor)
                return AIConstants.MoraleMultiplierMinor;
            return 0f;  // No morale effect
        }

        /// <summary>
        /// Applies morale shift to a single trait range.
        /// Direction determines if AI plays better or worse when challenged.
        /// </summary>
        private void ApplyMorale(TraitRange range, float moraleMultiplier)
        {
            if (moraleMultiplier == 0f || SubTraits.MoraleSensitivity == 0f)
                return;

            // MoraleDirection: +1 = rallies, -1 = demoralizes
            float shift = moraleMultiplier * SubTraits.MoraleSensitivity * SubTraits.MoraleDirection;
            range.Shift(shift);
        }

        // =====================================================================
        // ROLL EFFECTIVE TRAITS - Called at start of each AI turn
        // =====================================================================

        /// <summary>
        /// Rolls new effective traits for this turn.
        /// CALL THIS AT THE START OF EACH AI TURN.
        ///
        /// The process:
        /// 1. Copy base ranges
        /// 2. Apply difficulty scaling
        /// 3. Apply morale shifts (based on opponent's last score)
        /// 4. Apply situational shifts (score differential, pressure, hand quality, etc.)
        /// 5. Roll random values within the shifted ranges
        /// </summary>
        /// <param name="perceivedLead">How far ahead AI thinks it is (can be inaccurate)</param>
        /// <param name="myPressure">How trapped AI's glyphlings are (0-1)</param>
        /// <param name="opponentPressure">How trapped opponent's glyphlings are (0-1)</param>
        /// <param name="handQuality">How good AI's hand is (0-1)</param>
        /// <param name="momentum">Recent scoring trend (-1 to +1)</param>
        /// <param name="boardFillPercent">How full the board is (0-1)</param>
        /// <param name="difficulty">AI difficulty level</param>
        /// <param name="lastOpponentScore">Points opponent scored last turn</param>
        public void RollEffectiveTraits(
            float perceivedLead,
            float myPressure,
            float opponentPressure,
            float handQuality,
            float momentum,
            float boardFillPercent,
            AIDifficulty difficulty = AIDifficulty.FirstClass,
            int lastOpponentScore = 0)
        {
            // STEP 1: Copy base ranges (don't modify originals!)
            var shifted = BaseRanges.Clone();

            // STEP 2: Apply difficulty scaling
            shifted.ApplyDifficulty(difficulty);

            // STEP 3: Apply morale shifts
            float moraleMultiplier = GetMoraleMultiplier(lastOpponentScore);
            ApplyMorale(shifted.Aggression, moraleMultiplier);
            ApplyMorale(shifted.Greed, moraleMultiplier);
            ApplyMorale(shifted.Protectiveness, moraleMultiplier);
            ApplyMorale(shifted.Patience, moraleMultiplier);
            ApplyMorale(shifted.Spite, moraleMultiplier);
            ApplyMorale(shifted.Positional, moraleMultiplier);
            ApplyMorale(shifted.Cleverness, moraleMultiplier);
            ApplyMorale(shifted.Verbosity, moraleMultiplier);
            ApplyMorale(shifted.Opportunism, moraleMultiplier);
            ApplyMorale(shifted.RiskTolerance, moraleMultiplier);
            ApplyMorale(shifted.TrapFocus, moraleMultiplier);
            ApplyMorale(shifted.DenialFocus, moraleMultiplier);
            ApplyMorale(shifted.SetupFocus, moraleMultiplier);

            // STEP 4: Calculate endgame multiplier
            // As board fills up, situational shifts become more extreme
            float endgameMultiplier = 0f;
            if (boardFillPercent > AIConstants.BoardFillEndgameStart)
            {
                endgameMultiplier = (boardFillPercent - AIConstants.BoardFillEndgameStart) / AIConstants.BoardFillEndgameStart;
                endgameMultiplier *= SubTraits.EndgameAwareness;
            }

            // STEP 5: Apply situational shifts

            // --- SCORE DIFFERENTIAL ---
            if (perceivedLead < AIConstants.LeadWayBehind)
            {
                // WAY BEHIND: Desperation mode - go aggressive and risky
                shifted.Aggression.Shift(AIConstants.ShiftLarge);
                shifted.RiskTolerance.Shift(AIConstants.ShiftLarge);
                shifted.Patience.Shift(-AIConstants.ShiftLarge);
                shifted.Greed.ShiftMin(AIConstants.ShiftStandard);
            }
            else if (perceivedLead < AIConstants.LeadBehind)
            {
                // Moderately behind: increase aggression
                shifted.Aggression.Shift(AIConstants.ShiftStandard);
                shifted.RiskTolerance.Shift(AIConstants.ShiftStandard);
            }
            else if (perceivedLead > AIConstants.LeadWayAhead)
            {
                // WAY AHEAD: Can play aggressive OR protective
                shifted.Protectiveness.ShiftMin(AIConstants.ShiftStandard);
                shifted.Aggression.ShiftMax(AIConstants.ShiftStandard);
                shifted.RiskTolerance.Shift(-AIConstants.ShiftStandard);  // Play safer
            }
            else if (perceivedLead > AIConstants.LeadAhead)
            {
                // Moderately ahead: slightly more protective
                shifted.Protectiveness.ShiftMin(AIConstants.ShiftSmall);
            }

            // --- MY GLYPHLING PRESSURE (am I in danger?) ---
            if (myPressure >= AIConstants.PressureCritical)
            {
                // CRITICAL: Survival mode!
                float urgency = 1 + endgameMultiplier;  // Even more urgent late game
                shifted.Protectiveness.Shift(AIConstants.ShiftLarge * urgency);
                shifted.Aggression.ShiftMax(-AIConstants.ShiftStandard * urgency);
                shifted.Positional.Shift(AIConstants.ShiftMedium * urgency);
            }
            else if (myPressure >= AIConstants.PressureElevated)
            {
                // Elevated pressure: be more careful
                shifted.Protectiveness.Shift(AIConstants.ShiftStandard);
                shifted.Aggression.ShiftMax(-AIConstants.ShiftSmall);
            }

            // --- OPPONENT PRESSURE (are they in danger?) ---
            if (opponentPressure >= AIConstants.PressureCritical)
            {
                // THEY'RE NEARLY TRAPPED: Go for the kill!
                float killInstinct = 1 + endgameMultiplier;
                shifted.Aggression.Shift(AIConstants.ShiftMedium * killInstinct);
                shifted.Opportunism.ShiftMin(AIConstants.ShiftStandard);
                shifted.Greed.ShiftMax(-AIConstants.ShiftStandard);  // Score less important than trapping
            }
            else if (opponentPressure >= AIConstants.PressureElevated)
            {
                shifted.Aggression.ShiftMin(AIConstants.ShiftSmall);
            }

            // --- HAND QUALITY ---
            if (handQuality < AIConstants.HandQualityBad)
            {
                // BAD HAND: Lower word expectations, focus on trapping
                shifted.Patience.Shift(-AIConstants.ShiftMedium);
                shifted.Verbosity.ShiftMax(-AIConstants.ShiftStandard);
                shifted.Greed.ShiftMax(-AIConstants.ShiftStandard);
                shifted.TrapFocus.ShiftMin(AIConstants.ShiftMedium);
                shifted.Aggression.ShiftMin(AIConstants.ShiftStandard);
            }
            else if (handQuality < AIConstants.HandQualityMediocre)
            {
                // Mediocre hand: slight tangle boost
                shifted.TrapFocus.ShiftMin(AIConstants.ShiftSmall);
            }
            else if (handQuality > AIConstants.HandQualityGreat)
            {
                // GREAT HAND: Raise expectations!
                shifted.Verbosity.ShiftMin(AIConstants.ShiftStandard);
                shifted.Cleverness.ShiftMin(AIConstants.ShiftSmall);
                shifted.Greed.ShiftMin(AIConstants.ShiftSmall);
            }

            // --- MOMENTUM (recent scoring trend) ---
            float momEffect = SubTraits.MomentumSensitivity;
            if (momentum > AIConstants.MomentumHot)
            {
                // ON A HOT STREAK
                shifted.Aggression.ShiftMin(AIConstants.ShiftStandard * momEffect);
                shifted.RiskTolerance.ShiftMin(AIConstants.ShiftSmall * momEffect);
            }
            else if (momentum < AIConstants.MomentumCold)
            {
                // OPPONENT IS ROLLING
                shifted.Protectiveness.ShiftMin(AIConstants.ShiftStandard * momEffect);
                shifted.Spite.ShiftMin(AIConstants.ShiftSmall * momEffect);
            }

            // --- LATE GAME ---
            if (boardFillPercent > AIConstants.BoardFillLateGame)
            {
                shifted.Positional.Shift(AIConstants.ShiftMedium * endgameMultiplier);
                shifted.Aggression.ShiftMin(AIConstants.ShiftStandard * endgameMultiplier);
            }

            // STEP 6: Roll from shifted ranges to get this turn's values
            EffectiveTraits.Aggression = shifted.Aggression.Roll(_random);
            EffectiveTraits.Greed = shifted.Greed.Roll(_random);
            EffectiveTraits.Protectiveness = shifted.Protectiveness.Roll(_random);
            EffectiveTraits.Patience = shifted.Patience.Roll(_random);
            EffectiveTraits.Spite = shifted.Spite.Roll(_random);
            EffectiveTraits.Positional = shifted.Positional.Roll(_random);
            EffectiveTraits.Cleverness = shifted.Cleverness.Roll(_random);
            EffectiveTraits.Verbosity = shifted.Verbosity.Roll(_random);
            EffectiveTraits.Opportunism = shifted.Opportunism.Roll(_random);
            EffectiveTraits.RiskTolerance = shifted.RiskTolerance.Roll(_random);
            EffectiveTraits.TrapFocus = shifted.TrapFocus.Roll(_random);
            EffectiveTraits.DenialFocus = shifted.DenialFocus.Roll(_random);
            EffectiveTraits.SetupFocus = shifted.SetupFocus.Roll(_random);
        }

        /// <summary>
        /// Reseeds the random number generator (for reproducible AI behavior).
        /// </summary>
        public void SetSeed(int seed)
        {
            _random = new Random(seed);
        }
    }

    // =========================================================================
    // PRESET PERSONALITIES
    // =========================================================================

    /// <summary>
    /// Factory for creating preset personalities.
    /// Each has a distinct play style with pros and cons.
    /// </summary>
    public static class PersonalityPresets
    {
        /// <summary>
        /// BULLY: Aggressive disruptor
        ///
        /// PLAY STYLE: Focuses on blocking and trapping opponent.
        /// STRENGTHS: Constant pressure, good at trapping
        /// WEAKNESSES: Lower scoring focus, can be outscored
        /// MORALE: Rallies when challenged (gets even more aggressive)
        ///
        /// Best against: Passive players
        /// Weak against: High scorers who ignore the pressure
        /// </summary>
        public static Personality CreateBully()
        {
            return new Personality(
                "Bully",
                "Aggressive disruptor. Blocks and traps while scoring.",
                new PersonalityTraitRanges
                {
                    Aggression = new TraitRange(8, 10),       // Very aggressive
                    Greed = new TraitRange(4, 6),             // Moderate scoring focus
                    Protectiveness = new TraitRange(2, 4),    // Low - focuses on attack
                    Patience = new TraitRange(1, 3),          // Impatient
                    Spite = new TraitRange(7, 9),             // Spiteful
                    Positional = new TraitRange(5, 7),        // Board control matters
                    Cleverness = new TraitRange(5, 7),        // Moderate
                    Verbosity = new TraitRange(2, 4),         // Short words OK
                    Opportunism = new TraitRange(6, 8),       // Seizes chances
                    RiskTolerance = new TraitRange(6, 8),     // Takes risks
                    TrapFocus = new TraitRange(7, 10),        // TRAPPING PRIORITY
                    DenialFocus = new TraitRange(5, 7),       // Blocks words
                    SetupFocus = new TraitRange(2, 4)         // Doesn't plan ahead
                },
                new SubTraits
                {
                    PlanningHorizon = 1,
                    Flexibility = 0.4f,
                    HandOptimism = 0.5f,
                    EndgameAwareness = 0.7f,      // Knows when to go for tangle win
                    MomentumSensitivity = 0.6f,
                    MoraleDirection = 1f,          // RALLIES when challenged
                    MoraleSensitivity = 0.7f
                }
            );
        }

        /// <summary>
        /// SCHOLAR: Word perfectionist
        ///
        /// PLAY STYLE: Seeks longer, rarer, more impressive words.
        /// STRENGTHS: Uses obscure high-value words
        /// WEAKNESSES: Ignores 2-letter words, slow to adapt
        /// MORALE: Demoralizes when outplayed (plays worse)
        ///
        /// Best against: Players who don't know rare words
        /// Weak against: Aggressive players who pressure
        /// </summary>
        public static Personality CreateScholar()
        {
            return new Personality(
                "Scholar",
                "Word perfectionist. Seeks impressive long words.",
                new PersonalityTraitRanges
                {
                    Aggression = new TraitRange(3, 5),        // Not aggressive
                    Greed = new TraitRange(5, 7),             // Moderate scoring
                    Protectiveness = new TraitRange(4, 6),    // Moderate defense
                    Patience = new TraitRange(6, 8),          // Patient
                    Spite = new TraitRange(2, 4),             // Not spiteful
                    Positional = new TraitRange(3, 5),        // Low board focus
                    Cleverness = new TraitRange(4, 6),        // Moderate
                    Verbosity = new TraitRange(8, 10),        // LONG WORD PRIORITY
                    Opportunism = new TraitRange(4, 6),       // Moderate
                    RiskTolerance = new TraitRange(3, 5),     // Conservative
                    TrapFocus = new TraitRange(1, 3),         // Ignores trapping
                    DenialFocus = new TraitRange(1, 3),       // Ignores blocking
                    SetupFocus = new TraitRange(3, 5)         // Some planning
                },
                new SubTraits
                {
                    PlanningHorizon = 2,           // Thinks ahead
                    Flexibility = 0.4f,
                    HandOptimism = 0.3f,           // Perfectionist about hand
                    EndgameAwareness = 0.4f,
                    MomentumSensitivity = 0.3f,
                    MoraleDirection = -1f,         // DEMORALIZES when challenged
                    MoraleSensitivity = 0.4f
                }
            );
        }

        /// <summary>
        /// BUILDER: Patient architect
        ///
        /// PLAY STYLE: Creates setups for future high-scoring plays.
        /// STRENGTHS: Strategic positioning, multi-word setups
        /// WEAKNESSES: Tunnel vision, misses opponent threats
        /// MORALE: Demoralizes when builds are disrupted
        ///
        /// Best against: Players who don't notice setups
        /// Weak against: Aggressive players who disrupt plans
        /// </summary>
        public static Personality CreateBuilder()
        {
            return new Personality(
                "Builder",
                "Patient architect. Creates gaps and pillars for future plays.",
                new PersonalityTraitRanges
                {
                    Aggression = new TraitRange(2, 4),        // Low aggression
                    Greed = new TraitRange(3, 5),             // Delayed gratification
                    Protectiveness = new TraitRange(3, 5),    // Moderate
                    Patience = new TraitRange(8, 10),         // VERY PATIENT
                    Spite = new TraitRange(1, 3),             // Not spiteful
                    Positional = new TraitRange(8, 10),       // BOARD CONTROL PRIORITY
                    Cleverness = new TraitRange(6, 8),        // Good at combos
                    Verbosity = new TraitRange(5, 7),         // Moderate words
                    Opportunism = new TraitRange(2, 4),       // Sticks to plan
                    RiskTolerance = new TraitRange(3, 5),     // Conservative
                    TrapFocus = new TraitRange(2, 4),         // Low
                    DenialFocus = new TraitRange(1, 3),       // Tunnel vision
                    SetupFocus = new TraitRange(8, 10)        // SETUP PRIORITY
                },
                new SubTraits
                {
                    PlanningHorizon = 2,           // Plans ahead
                    Flexibility = 0.3f,            // Stubborn about plans
                    HandOptimism = 0.4f,
                    EndgameAwareness = 0.5f,
                    MomentumSensitivity = 0.3f,
                    MoraleDirection = -1f,         // Demoralizes when disrupted
                    MoraleSensitivity = 0.5f
                }
            );
        }

        /// <summary>
        /// BALANCED: Well-rounded generalist
        ///
        /// PLAY STYLE: Adapts to situation, no extreme tendencies.
        /// STRENGTHS: Flexible, handles any situation
        /// WEAKNESSES: No standout capabilities
        /// MORALE: Stoic - unaffected by opponent
        ///
        /// Best against: Predictable personalities
        /// Weak against: Specialists in favorable matchups
        /// </summary>
        public static Personality CreateBalanced()
        {
            return new Personality(
                "Balanced",
                "Well-rounded generalist. Adapts without extremes.",
                new PersonalityTraitRanges
                {
                    Aggression = new TraitRange(4, 6),
                    Greed = new TraitRange(4, 6),
                    Protectiveness = new TraitRange(4, 6),
                    Patience = new TraitRange(4, 6),
                    Spite = new TraitRange(4, 6),
                    Positional = new TraitRange(4, 6),
                    Cleverness = new TraitRange(4, 6),
                    Verbosity = new TraitRange(4, 6),
                    Opportunism = new TraitRange(4, 6),
                    RiskTolerance = new TraitRange(4, 6),
                    TrapFocus = new TraitRange(4, 6),
                    DenialFocus = new TraitRange(3, 5),
                    SetupFocus = new TraitRange(4, 6)
                },
                new SubTraits
                {
                    PlanningHorizon = 1,
                    Flexibility = 0.5f,
                    HandOptimism = 0.5f,
                    EndgameAwareness = 0.5f,
                    MomentumSensitivity = 0.5f,
                    MoraleDirection = 0f,          // STOIC
                    MoraleSensitivity = 0f         // Unaffected by opponent
                }
            );
        }

        /// <summary>
        /// Gets a personality by name (case-insensitive).
        /// Returns Balanced if name not found.
        /// </summary>
        public static Personality GetByName(string name)
        {
            switch (name.ToLower())
            {
                case "bully": return CreateBully();
                case "scholar": return CreateScholar();
                case "builder": return CreateBuilder();
                case "balanced": return CreateBalanced();
                default: return CreateBalanced();
            }
        }

        /// <summary>
        /// Gets all available personality names.
        /// </summary>
        public static string[] GetAllNames()
        {
            return new string[]
            {
                "Bully", "Scholar", "Builder", "Balanced"
            };
        }
    }
}
