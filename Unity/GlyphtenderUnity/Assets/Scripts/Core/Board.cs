// =============================================================================
// Board.cs - Hexagonal Grid System
// =============================================================================
// This file defines the hex coordinate system and board layout.
//
// KEY CONCEPTS:
// - HexCoord: A position on the hex grid (column, row)
// - Board: The game board shape (which hexes exist)
// - Leylines: Straight lines across the board in 6 directions
//
// COORDINATE SYSTEM:
// - Flat-top hexagons arranged in offset columns
// - Column 0 is leftmost, increases going right
// - Row 0 is topmost in each column, increases going down
// - Even/odd columns have slightly different neighbor offsets
//
// DIRECTION INDICES (used throughout the codebase):
//   0 = North (straight up)
//   1 = Northeast (up-right diagonal)
//   2 = Southeast (down-right diagonal)
//   3 = South (straight down)
//   4 = Southwest (down-left diagonal)
//   5 = Northwest (up-left diagonal)
// =============================================================================

using System;
using System.Collections.Generic;

namespace Glyphtender.Core
{
    /// <summary>
    /// A position on the hexagonal grid.
    /// Immutable struct - once created, cannot be changed.
    /// Use this to identify any hex on the board.
    /// </summary>
    public struct HexCoord : IEquatable<HexCoord>
    {
        // Column = which vertical column (0 = leftmost)
        public readonly int Column;

        // Row = position within that column (0 = topmost hex in column)
        public readonly int Row;

        public HexCoord(int column, int row)
        {
            Column = column;
            Row = row;
        }

        // =====================================================================
        // CUBE COORDINATES
        // =====================================================================
        // Hex grids can use "cube coordinates" (x, y, z where x+y+z=0)
        // This third coordinate is useful for distance calculations.
        // We derive it from column and row rather than storing it.
        // =====================================================================

        /// <summary>
        /// The third cube coordinate, derived from Column and Row.
        /// Used internally for distance calculations.
        /// </summary>
        public int CubeCoordinate => -Column - Row;

        // =====================================================================
        // NEIGHBOR DIRECTIONS
        // =====================================================================
        // In an offset column hex grid, getting neighbors is tricky:
        // - Even columns (0, 2, 4...) have one set of offsets
        // - Odd columns (1, 3, 5...) have a different set
        // This is because the columns are staggered vertically.
        // =====================================================================

        /// <summary>
        /// Neighbor offsets for hexes in EVEN columns (0, 2, 4, 6, 8, 10...)
        /// Index matches direction: 0=North, 1=NE, 2=SE, 3=South, 4=SW, 5=NW
        /// </summary>
        public static readonly HexCoord[] DirectionsEvenCol = new HexCoord[]
        {
            new HexCoord(0, -1),   // 0: North (same column, row - 1)
            new HexCoord(1, -1),   // 1: Northeast (right column, row - 1)
            new HexCoord(1, 0),    // 2: Southeast (right column, same row)
            new HexCoord(0, 1),    // 3: South (same column, row + 1)
            new HexCoord(-1, 0),   // 4: Southwest (left column, same row)
            new HexCoord(-1, -1)   // 5: Northwest (left column, row - 1)
        };

        /// <summary>
        /// Neighbor offsets for hexes in ODD columns (1, 3, 5, 7, 9...)
        /// Index matches direction: 0=North, 1=NE, 2=SE, 3=South, 4=SW, 5=NW
        /// </summary>
        public static readonly HexCoord[] DirectionsOddCol = new HexCoord[]
        {
            new HexCoord(0, -1),   // 0: North (same column, row - 1)
            new HexCoord(1, 0),    // 1: Northeast (right column, same row)
            new HexCoord(1, 1),    // 2: Southeast (right column, row + 1)
            new HexCoord(0, 1),    // 3: South (same column, row + 1)
            new HexCoord(-1, 1),   // 4: Southwest (left column, row + 1)
            new HexCoord(-1, 0)    // 5: Northwest (left column, same row)
        };

        /// <summary>
        /// Gets the neighboring hex in the given direction (0-5).
        /// Direction 0 = North, then clockwise: NE, SE, S, SW, NW.
        /// </summary>
        /// <param name="direction">0-5, wraps around if larger</param>
        /// <returns>The HexCoord of the neighbor (may be off-board)</returns>
        public HexCoord GetNeighbor(int direction)
        {
            // Pick the right offset array based on even/odd column
            var dirs = (Column % 2 == 0) ? DirectionsEvenCol : DirectionsOddCol;

            // Get the offset for this direction (mod 6 to handle any number)
            var dir = dirs[direction % 6];

            // Add offset to current position to get neighbor
            return new HexCoord(Column + dir.Column, Row + dir.Row);
        }

        /// <summary>
        /// Gets all 6 neighbors of this hex.
        /// Note: Some may be off the board - use Board.IsBoardHex() to check.
        /// </summary>
        public IEnumerable<HexCoord> GetAllNeighbors()
        {
            for (int i = 0; i < 6; i++)
            {
                yield return GetNeighbor(i);
            }
        }

        /// <summary>
        /// Calculates the distance (in hex steps) to another hex.
        /// Uses cube coordinate formula for accurate hex distance.
        /// This is the ONLY correct way to calculate hex distance - don't duplicate!
        /// </summary>
        /// <param name="other">Target hex</param>
        /// <returns>Number of steps to reach the other hex</returns>
        public int DistanceTo(HexCoord other)
        {
            // Cube coordinate distance formula:
            // distance = (|dx| + |dy| + |dz|) / 2
            // where z is derived from x and y (since x + y + z = 0)
            return (Math.Abs(Column - other.Column)
                  + Math.Abs(Row - other.Row)
                  + Math.Abs(CubeCoordinate - other.CubeCoordinate)) / 2;
        }

        // =====================================================================
        // OPERATORS - Allow using +, -, ==, != with HexCoords
        // =====================================================================

        public static HexCoord operator +(HexCoord a, HexCoord b)
        {
            return new HexCoord(a.Column + b.Column, a.Row + b.Row);
        }

        public static HexCoord operator -(HexCoord a, HexCoord b)
        {
            return new HexCoord(a.Column - b.Column, a.Row - b.Row);
        }

        public static bool operator ==(HexCoord a, HexCoord b)
        {
            return a.Column == b.Column && a.Row == b.Row;
        }

        public static bool operator !=(HexCoord a, HexCoord b)
        {
            return !(a == b);
        }

        // =====================================================================
        // EQUALITY - Required for using HexCoord in dictionaries and hashsets
        // =====================================================================

        public bool Equals(HexCoord other)
        {
            return Column == other.Column && Row == other.Row;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Column, Row);
        }

        /// <summary>
        /// Returns "(Column, Row)" for debugging.
        /// </summary>
        public override string ToString()
        {
            return $"({Column}, {Row})";
        }
    }

    // =========================================================================
    // BOARD SIZE OPTIONS
    // =========================================================================

    /// <summary>
    /// Available board sizes. Each has a different shape and hex count.
    /// </summary>
    public enum BoardSize
    {
        Small,   // 11 columns, 85 hexes - standard 2-player size
        Large    // 13 columns, 106 hexes - for more players or longer games
    }

    /// <summary>
    /// Configuration data that defines a board's shape.
    /// Each column can have a different height and starting row.
    /// </summary>
    public class BoardConfig
    {
        /// <summary>How many columns (vertical strips) the board has.</summary>
        public int Columns { get; }

        /// <summary>How many hexes tall each column is. Array index = column number.</summary>
        public int[] ColumnHeights { get; }

        /// <summary>
        /// The starting row for each column. This creates the diamond shape.
        /// Higher numbers = column starts lower on screen.
        /// </summary>
        public int[] StartRows { get; }

        public BoardConfig(int columns, int[] columnHeights, int[] startRows)
        {
            Columns = columns;
            ColumnHeights = columnHeights;
            StartRows = startRows;
        }

        // =====================================================================
        // PREDEFINED BOARD CONFIGURATIONS
        // =====================================================================
        // The shape is created by varying heights and start rows.
        // Middle columns are taller and start higher to create diamond shape.
        // =====================================================================

        /// <summary>
        /// Small board: 11 columns, ~85 hexes. Good for 2 players.
        /// </summary>
        public static readonly BoardConfig Small = new BoardConfig(
            columns: 11,
            //              Col:  0  1  2  3  4  5  6  7  8  9  10
            columnHeights: new[] { 4, 7, 8, 9, 10, 9, 10, 9, 8, 7, 4 },
            startRows:     new[] { 4, 2, 2, 1, 1, 1, 1, 1, 2, 2, 4 }
        );

        /// <summary>
        /// Large board: 13 columns, ~106 hexes. Good for 3-4 players.
        /// </summary>
        public static readonly BoardConfig Large = new BoardConfig(
            columns: 13,
            //              Col:  0  1  2  3  4   5  6   7  8   9  10 11 12
            columnHeights: new[] { 5, 8, 9, 10, 11, 10, 11, 10, 11, 10, 9, 8, 5 },
            startRows:     new[] { 4, 2, 2, 1, 1, 1, 1, 1, 1, 1, 2, 2, 4 }
        );

        /// <summary>
        /// Gets the configuration for a board size.
        /// </summary>
        public static BoardConfig GetConfig(BoardSize size)
        {
            switch (size)
            {
                case BoardSize.Large: return Large;
                case BoardSize.Small:
                default: return Small;
            }
        }
    }

    // =========================================================================
    // THE BOARD CLASS
    // =========================================================================

    /// <summary>
    /// The game board - knows which hexes exist and their relationships.
    /// Does NOT store game state (tiles, glyphlings) - see GameState for that.
    /// </summary>
    public class Board
    {
        // All hexes that are part of the board (for quick "is this on the board?" checks)
        private readonly HashSet<HexCoord> _boardHexes;

        // Hexes on the edge of the board (have at least one neighbor off-board)
        private readonly HashSet<HexCoord> _perimeterHexes;

        /// <summary>Which size board this is (Small or Large).</summary>
        public BoardSize Size { get; }

        /// <summary>How many columns the board has.</summary>
        public int Columns { get; }

        /// <summary>
        /// Creates a new board with default (Small) size.
        /// </summary>
        public Board() : this(BoardSize.Small) { }

        /// <summary>
        /// Creates a new board with the specified size.
        /// </summary>
        public Board(BoardSize size)
        {
            Size = size;
            _boardHexes = new HashSet<HexCoord>();
            _perimeterHexes = new HashSet<HexCoord>();

            var config = BoardConfig.GetConfig(size);
            Columns = config.Columns;
            InitializeBoard(config);
        }

        /// <summary>
        /// Builds the board by adding all hexes based on the configuration.
        /// </summary>
        private void InitializeBoard(BoardConfig config)
        {
            // FIRST PASS: Create all the hexes
            // Go through each column and add hexes based on height and start row
            for (int col = 0; col < config.Columns; col++)
            {
                int height = config.ColumnHeights[col];  // How many hexes in this column
                int rStart = config.StartRows[col];       // What row number to start at

                // Add each hex in this column
                for (int row = 0; row < height; row++)
                {
                    _boardHexes.Add(new HexCoord(col, rStart + row));
                }
            }

            // SECOND PASS: Figure out which hexes are on the edge
            // A hex is on the perimeter if any of its neighbors are off the board
            foreach (var hex in _boardHexes)
            {
                if (IsOnPerimeter(hex))
                {
                    _perimeterHexes.Add(hex);
                }
            }
        }

        /// <summary>
        /// Checks if a hex is on the edge of the board.
        /// Used during initialization to build the perimeter set.
        /// </summary>
        private bool IsOnPerimeter(HexCoord coord)
        {
            // Check all 6 neighbors - if ANY is off the board, we're on the perimeter
            foreach (var neighbor in coord.GetAllNeighbors())
            {
                if (!_boardHexes.Contains(neighbor))
                {
                    return true;
                }
            }
            return false;
        }

        // =====================================================================
        // POSITION CHECKS - Use these to validate positions
        // =====================================================================

        /// <summary>
        /// Returns true if this position is on the board.
        /// Use this before trying to access a hex.
        /// </summary>
        public bool IsBoardHex(HexCoord coord)
        {
            return _boardHexes.Contains(coord);
        }

        /// <summary>
        /// Returns true if this hex is on the edge of the board.
        /// Edge hexes have fewer neighbors and are often less valuable positions.
        /// </summary>
        public bool IsPerimeterHex(HexCoord coord)
        {
            return _perimeterHexes.Contains(coord);
        }

        /// <summary>
        /// Returns true if this hex is inside the board (not on the edge).
        /// Interior hexes have all 6 neighbors on the board.
        /// </summary>
        public bool IsInteriorHex(HexCoord coord)
        {
            return _boardHexes.Contains(coord) && !_perimeterHexes.Contains(coord);
        }

        // =====================================================================
        // HEX COLLECTIONS - Use these to iterate over hexes
        // =====================================================================

        /// <summary>All hexes on the board.</summary>
        public IEnumerable<HexCoord> BoardHexes => _boardHexes;

        /// <summary>Only edge hexes (have at least one neighbor off-board).</summary>
        public IEnumerable<HexCoord> PerimeterHexes => _perimeterHexes;

        /// <summary>Only interior hexes (all 6 neighbors are on the board).</summary>
        public IEnumerable<HexCoord> InteriorHexes
        {
            get
            {
                foreach (var hex in _boardHexes)
                {
                    if (!_perimeterHexes.Contains(hex))
                    {
                        yield return hex;
                    }
                }
            }
        }

        /// <summary>Total number of hexes on the board.</summary>
        public int HexCount => _boardHexes.Count;

        /// <summary>Number of interior (non-edge) hexes.</summary>
        public int InteriorHexCount => _boardHexes.Count - _perimeterHexes.Count;

        /// <summary>The middle column of the board (useful for starting positions).</summary>
        public int CenterColumn => Columns / 2;

        // =====================================================================
        // NEIGHBOR AND LEYLINE HELPERS
        // =====================================================================

        /// <summary>
        /// Gets neighbors of a hex that are actually on the board.
        /// Filters out any neighbors that would be off the edge.
        /// </summary>
        public IEnumerable<HexCoord> GetValidNeighbors(HexCoord coord)
        {
            foreach (var neighbor in coord.GetAllNeighbors())
            {
                if (IsBoardHex(neighbor))
                {
                    yield return neighbor;
                }
            }
        }

        /// <summary>
        /// Gets all hexes in a straight line from a starting position.
        /// A "leyline" is a line of hexes going in one of 6 directions.
        /// Used for movement (glyphlings move along leylines) and word detection.
        /// </summary>
        /// <param name="start">Starting hex (not included in result)</param>
        /// <param name="direction">Direction to travel (0-5)</param>
        /// <returns>List of hexes from start going in that direction until edge of board</returns>
        public List<HexCoord> GetLeyline(HexCoord start, int direction)
        {
            var result = new List<HexCoord>();

            // Start from the first neighbor in that direction
            var current = start.GetNeighbor(direction);

            // Keep going until we fall off the board
            while (IsBoardHex(current))
            {
                result.Add(current);
                current = current.GetNeighbor(direction);
            }

            return result;
        }
    }
}
