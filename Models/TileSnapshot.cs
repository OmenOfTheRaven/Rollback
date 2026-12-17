using System;

namespace RollbackPlugin.Models
{
    /// <summary>
    /// Full state of a single tile at edit time, field-for-field with Terraria's
    /// packed Tile struct (a partial restore would leave visible seams).
    /// </summary>
    public class TileSnapshot
    {
        public int X { get; set; }
        public int Y { get; set; }
        public DateTime Time { get; set; }
        public string PlayerName { get; set; }
        public bool IsActive { get; set; }
        public ushort TileType { get; set; }
        public ushort WallType { get; set; }
        public byte LiquidAmount { get; set; }
        public byte LiquidType { get; set; }
        public byte Slope { get; set; }
        public bool IsHalfBlock { get; set; }
        public byte Color { get; set; }
        public byte WallColor { get; set; }
        public short FrameX { get; set; }
        public short FrameY { get; set; }

        // Wires and actuators
        public bool HasRedWire { get; set; }
        public bool HasBlueWire { get; set; }
        public bool HasGreenWire { get; set; }
        public bool HasYellowWire { get; set; }
        public bool HasActuator { get; set; }
        public bool IsActuated { get; set; }
    }
}
