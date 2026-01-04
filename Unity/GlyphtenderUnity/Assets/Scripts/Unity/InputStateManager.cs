// =============================================================================
// InputStateManager.cs - Centralized Input State Tracking
// =============================================================================
// This file tracks input/UI state separately from game state.
// Enables future multiplayer: game state syncs over network, input is local.
//
// TRACKS:
// - IsGlyphlingDragging: Whether a glyphling is being dragged
// - IsTileDragging: Whether a hand tile is being dragged
// - CurrentlyPlacedTile: Reference to return tile to hand on cancel
// =============================================================================

using UnityEngine;

namespace Glyphtender.Unity
{
    /// <summary>
    /// Centralized input state tracking.
    /// Game state lives in GameManager, input state lives here.
    /// </summary>
    public class InputStateManager : MonoBehaviour
    {
        public static InputStateManager Instance { get; private set; }

        /// <summary>
        /// True if any glyphling is currently being dragged.
        /// </summary>
        public bool IsGlyphlingDragging { get; set; }

        /// <summary>
        /// True if any hand tile is currently being dragged.
        /// </summary>
        public bool IsTileDragging { get; set; }

        /// <summary>
        /// Reference to the HandTileDragHandler that has placed a tile on the board.
        /// Used to return tile to hand when move is cancelled.
        /// </summary>
        public HandTileDragHandler CurrentlyPlacedTile { get; set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// Resets all input state. Call when game restarts or turn changes.
        /// </summary>
        public void Reset()
        {
            IsGlyphlingDragging = false;
            IsTileDragging = false;
            CurrentlyPlacedTile = null;
        }

        /// <summary>
        /// Ensures InputStateManager exists in scene.
        /// </summary>
        public static InputStateManager EnsureExists()
        {
            if (Instance == null)
            {
                var go = new GameObject("InputStateManager");
                Instance = go.AddComponent<InputStateManager>();
            }
            return Instance;
        }
    }
}