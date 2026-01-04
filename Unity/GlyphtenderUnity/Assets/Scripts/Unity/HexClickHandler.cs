// =============================================================================
// HexClickHandler.cs - Tap Input for Hexes
// =============================================================================
// This file handles tap/click input on hex tiles for the Tap input mode.
// Attached to each hex GameObject by BoardRenderer during board creation.
//
// INPUT FLOW:
// 1. Tap hex with your glyphling -> Select that glyphling (show valid moves)
// 2. Tap valid move hex -> Select as destination (show valid casts)
// 3. Tap valid cast hex -> Select as cast position
// 4. Confirm button -> Execute move
//
// Only active when GameManager.CurrentInputMode is Tap (not Drag).
// =============================================================================

using UnityEngine;
using Glyphtender.Core;

namespace Glyphtender.Unity
{
    /// <summary>
    /// Handles tap input on hex tiles.
    /// Attached to each hex GameObject by BoardRenderer.
    /// Only active when GameManager.CurrentInputMode is Tap.
    /// </summary>
    public class HexClickHandler : MonoBehaviour
    {
        public HexCoord Coord { get; set; }
        public BoardRenderer BoardRenderer { get; set; }

        private void OnMouseDown()
        {
            // Block input when menu is open
            if (MenuController.Instance != null && MenuController.Instance.IsOpen)
                return;

            // Only handle in tap mode
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.CurrentInputMode != GameManager.InputMode.Tap)
                return;

            // Don't allow board interaction during cycle mode
            if (GameManager.Instance.CurrentTurnState == GameTurnState.CycleMode)
                return;

            var state = GameManager.Instance.GameState;

            // Handle draft phase
            if (state.Phase == GamePhase.Draft)
            {
                if (GameManager.Instance.ValidDraftPlacements.Contains(Coord))
                {
                    GameManager.Instance.SelectDraftPosition(Coord);
                }
                return;
            }

            // First, check if there's a glyphling at this hex
            Glyphling glyphlingHere = BoardRenderer.GetGlyphlingAt(Coord);

            // If there's a glyphling here and it belongs to current player, select it
            if (glyphlingHere != null && glyphlingHere.Owner == state.CurrentPlayer)
            {
                // If we're mid-turn, reset the current move first
                var turnState = GameManager.Instance.CurrentTurnState;
                if (turnState == GameTurnState.GlyphlingSelected ||
                    turnState == GameTurnState.MovePending ||
                    turnState == GameTurnState.ReadyToConfirm)
                {
                    // Return any placed hand tile back to hand
                    HandTileDragHandler.ReturnCurrentlyPlacedTile();
                    GameManager.Instance.ResetMove();
                }

                GameManager.Instance.SelectGlyphling(glyphlingHere);
                return;
            }

            // Otherwise, check for valid moves/casts
            if (GameManager.Instance.ValidMoves.Contains(Coord))
            {
                GameManager.Instance.SelectDestination(Coord);
            }
            else if (GameManager.Instance.ValidCasts.Contains(Coord))
            {
                GameManager.Instance.SelectCastPosition(Coord);
            }
        }
    }
}