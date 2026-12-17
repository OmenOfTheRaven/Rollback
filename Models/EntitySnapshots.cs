using System;

namespace RollbackPlugin.Models
{
    /// <summary>
    /// Snapshot of a sign's text content (Main.sign[], Sign.ReadSign()).
    /// </summary>
    public class SignSnapshot
    {
        public int X { get; set; }
        public int Y { get; set; }
        public DateTime Time { get; set; }
        public string PlayerName { get; set; }
        public string Text { get; set; }
    }

    /// <summary>
    /// Generic TileEntity snapshot using binary serialization
    /// (ItemFrame, LogicSensor, TeleportationPylon, etc.).
    /// </summary>
    public class TileEntitySnapshot
    {
        public int X { get; set; }
        public int Y { get; set; }
        public DateTime Time { get; set; }
        public string PlayerName { get; set; }
        public byte Type { get; set; }
        public int ID { get; set; }
        public byte[] Data { get; set; }
    }
}
