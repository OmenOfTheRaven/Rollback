using System;

namespace RollbackPlugin.Models
{
    /// <summary>
    /// Snapshot of a chest's contents captured before an edit (up to 40 slots).
    /// Chests live in Main.chest[], indexed by Chest.FindChest(x, y).
    /// </summary>
    public class ChestSnapshot
    {
        public int X { get; set; }
        public int Y { get; set; }
        public DateTime Time { get; set; }
        public string PlayerName { get; set; }
        public string ChestName { get; set; }
        public ChestItemSnapshot[] Items { get; set; }
    }

    /// <summary>
    /// Single item in a chest slot.
    /// </summary>
    public class ChestItemSnapshot
    {
        public int Type { get; set; }
        public int Stack { get; set; }
        public int Prefix { get; set; }
    }
}
