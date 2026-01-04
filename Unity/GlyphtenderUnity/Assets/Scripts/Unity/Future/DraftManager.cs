// NOTE: This file is prepared for future refactoring of GameManager.
// GameManager is currently ~1100 lines and handles too many responsibilities.
//
// To integrate this class:
// 1. Add DraftManager component to the same GameObject as GameManager
// 2. Have GameManager delegate draft operations to DraftManager
// 3. Subscribe GameManager to DraftManager's events
// 4. Update BoardRenderer/HandController to use DraftManager for draft state
//
// This is a non-trivial refactoring that should be tested thoroughly.

using UnityEngine;
using Glyphtender.Core;
using System.Collections.Generic;

namespace Glyphtender.Unity
{
    /// <summary>
    /// Manages draft phase logic - placing glyphlings before the game begins.
    /// </summary>
    public class DraftManager : MonoBehaviour
    {
        public static DraftManager Instance { get; private set; }

        // Draft state
        public HexCoord? PendingDraftPosition { get; private set; }
        public Glyphling SelectedDraftGlyphling { get; private set; }
        public List<HexCoord> ValidDraftPlacements { get; private set; }

        // Events
        public event System.Action OnDraftSelectionChanged;
        public event System.Action OnDraftComplete;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ValidDraftPlacements = new List<HexCoord>();
        }

        /// <summary>
        /// Initializes the draft phase for a new game.
        /// </summary>
        public void InitializeDraft(GameState state)
        {
            ClearSelection();
            ValidDraftPlacements = GameRules.GetValidDraftPlacements(state);
        }

        /// <summary>
        /// Called when player drops a glyphling on a hex during draft phase (preview, not confirmed).
        /// </summary>
        public bool SelectDraftPosition(GameState state, HexCoord position)
        {
            if (state.Phase != GamePhase.Draft)
                return false;

            if (SelectedDraftGlyphling == null)
                return false;

            if (!ValidDraftPlacements.Contains(position))
                return false;

            PendingDraftPosition = position;
            ValidDraftPlacements.Clear();

            OnDraftSelectionChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Called when player selects a glyphling from hand during draft phase.
        /// </summary>
        public bool SelectDraftGlyphlingFromHand(GameState state, Glyphling glyphling)
        {
            if (state.Phase != GamePhase.Draft)
                return false;

            if (glyphling.Owner != state.CurrentDrafter)
                return false;

            if (glyphling.IsPlaced)
                return false;

            SelectedDraftGlyphling = glyphling;
            PendingDraftPosition = null;
            ValidDraftPlacements = GameRules.GetValidDraftPlacements(state);

            OnDraftSelectionChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Called when player picks up a pending draft glyphling from the board to reposition it.
        /// </summary>
        public bool PickUpPendingDraftGlyphling(GameState state)
        {
            if (state.Phase != GamePhase.Draft)
                return false;

            if (PendingDraftPosition == null)
                return false;

            PendingDraftPosition = null;
            ValidDraftPlacements = GameRules.GetValidDraftPlacements(state);

            OnDraftSelectionChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Confirms the pending draft placement.
        /// Returns true if draft is now complete.
        /// </summary>
        public bool ConfirmDraftPlacement(GameState state)
        {
            if (state.Phase != GamePhase.Draft)
                return false;

            if (PendingDraftPosition == null || SelectedDraftGlyphling == null)
                return false;

            bool success = GameRules.PlaceDraftGlyphling(state, PendingDraftPosition.Value);
            if (!success)
                return false;

            ClearSelection();

            bool draftComplete = state.Phase == GamePhase.Play;
            if (draftComplete)
            {
                OnDraftComplete?.Invoke();
            }
            else
            {
                // More picks remaining - refresh valid placements
                ValidDraftPlacements = GameRules.GetValidDraftPlacements(state);
            }

            OnDraftSelectionChanged?.Invoke();
            return draftComplete;
        }

        /// <summary>
        /// Cancels the current draft placement, returning glyphling to hand.
        /// </summary>
        public void CancelDraftPlacement(GameState state)
        {
            if (state.Phase != GamePhase.Draft)
                return;

            ClearSelection();
            OnDraftSelectionChanged?.Invoke();
        }

        /// <summary>
        /// Clears all draft selection state.
        /// </summary>
        public void ClearSelection()
        {
            PendingDraftPosition = null;
            SelectedDraftGlyphling = null;
            ValidDraftPlacements.Clear();
        }

        /// <summary>
        /// Returns true if there's a pending draft position that can be confirmed.
        /// </summary>
        public bool HasPendingPlacement => PendingDraftPosition != null && SelectedDraftGlyphling != null;
    }
}
