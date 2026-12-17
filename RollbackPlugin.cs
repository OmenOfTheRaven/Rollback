using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Timers;
using Newtonsoft.Json;
using RollbackPlugin.Models;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Tile_Entities;
using Terraria.ID;
using Terraria.ObjectData;
using TerrariaApi.Server;
using TShockAPI;

namespace RollbackPlugin
{
    /// <summary>
    /// Tracks tile edit history and reverts changes by radius and time via /rollback.
    /// Oldest snapshot per tile wins (ConcurrentDictionary keyed by X,Y), so rollback
    /// is O(tiles in radius) and memory is capped at one entry per edited tile.
    /// </summary>
    [ApiVersion(2, 1)]
    public class RollbackPlugin : TerrariaPlugin
    {
        public override string Name => "Rollback";
        public override string Author => "OmenOfTheRaven";
        public override string Description => "Tracks tile edit history and allows reverting changes by radius and time window.";

        public override Version Version =>
            System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;

        private RollbackConfig _config;

        private readonly ConcurrentDictionary<(int X, int Y), TileSnapshot> _history = new();
        private readonly ConcurrentDictionary<(int X, int Y), ChestSnapshot> _chestHistory = new();
        private readonly ConcurrentDictionary<(int X, int Y), SignSnapshot> _signHistory = new();
        private readonly ConcurrentDictionary<(int X, int Y), TileEntitySnapshot> _tileEntityHistory = new();
        private readonly ConcurrentQueue<TileSnapshot> _pendingFlush = new();

        private Timer _flushTimer;

        private string ConfigDir => Path.Combine(TShock.SavePath, "rollback");
        private string ConfigPath => Path.Combine(ConfigDir, "config.json");
        private string LogPath => Path.Combine(ConfigDir, "log.jsonl");

        public RollbackPlugin(Main game) : base(game) { }

        public override void Initialize()
        {
            LoadConfig();

            if (_config.PersistToDisk)
            {
                LoadPersistedHistory();
            }

            GetDataHandlers.TileEdit += OnTileEdit;

            _flushTimer = new Timer(10000);
            _flushTimer.Elapsed += (s, e) => FlushAndPrune();
            _flushTimer.AutoReset = true;
            _flushTimer.Start();

            Commands.ChatCommands.Add(new Command("rollback.use", RollbackCommand, "rollback")
            {
                HelpText = "Reverts tile edits. Usage: /rollback <radius> <minutes> [player]"
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                GetDataHandlers.TileEdit -= OnTileEdit;
                Commands.ChatCommands.RemoveAll(c => c.CommandDelegate == RollbackCommand);
                _flushTimer?.Stop();
                _flushTimer?.Dispose();
                FlushAndPrune();
            }
            base.Dispose(disposing);
        }

        private void LoadConfig()
        {
            Directory.CreateDirectory(ConfigDir);

            if (File.Exists(ConfigPath))
            {
                try
                {
                    _config = JsonConvert.DeserializeObject<RollbackConfig>(File.ReadAllText(ConfigPath))
                              ?? new RollbackConfig();
                }
                catch
                {
                    _config = new RollbackConfig();
                }
            }
            else
            {
                _config = new RollbackConfig();
            }

            File.WriteAllText(ConfigPath, JsonConvert.SerializeObject(_config, Formatting.Indented));
        }

        /// <summary>
        /// Replays log.jsonl into memory on startup (PersistToDisk), keeping only
        /// the oldest snapshot per tile and rewriting the file with survivors.
        /// </summary>
        private void LoadPersistedHistory()
        {
            if (!File.Exists(LogPath)) return;

            DateTime cutoff = DateTime.UtcNow.AddMinutes(-_config.RetentionMinutes);
            var loaded = new List<TileSnapshot>();

            foreach (var line in File.ReadLines(LogPath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var snap = JsonConvert.DeserializeObject<TileSnapshot>(line);
                    if (snap != null && snap.Time >= cutoff)
                    {
                        loaded.Add(snap);
                    }
                }
                catch { /* one malformed JSONL line shouldn't invalidate the rest */ }
            }

            var deduped = loaded
                .GroupBy(s => (s.X, s.Y))
                .Select(g => g.OrderBy(s => s.Time).First())
                .ToList();

            foreach (var snap in deduped)
            {
                _history.TryAdd((snap.X, snap.Y), snap);
            }

            File.WriteAllLines(LogPath, deduped.Select(s => JsonConvert.SerializeObject(s)));
            TShock.Log.ConsoleInfo($"[Rollback] Loaded {deduped.Count} entries from persisted log.");
        }

        /// <summary>
        /// TileEdit handler (hot path). Captures all tiles of multi-tile furniture,
        /// plus chest contents when a chest tile is edited.
        /// </summary>
        private void OnTileEdit(object sender, GetDataHandlers.TileEditEventArgs e)
        {
            if (!_config.Enabled) return;
            if (e.Handled) return;

            var tile = Main.tile[e.X, e.Y];

            CaptureSignIfNeeded(e.X, e.Y, e.Player?.Name ?? "?");
            CaptureTileEntityIfNeeded(e.X, e.Y, e.Player?.Name ?? "?");
            CaptureChestIfNeeded(e.X, e.Y, e.Player?.Name ?? "?");

            TileObjectData data = null;
            if (tile.type < TileObjectData._data.Count)
            {
                data = TileObjectData._data[tile.type];
            }

            if (data != null && (data.Width > 1 || data.Height > 1))
            {
                int size = 16 + data.CoordinatePadding;
                int frameX = tile.frameX % (size * data.Width) / size;
                int frameY = tile.frameY % (size * data.Height) / size;

                int originX = e.X - frameX;
                int originY = e.Y - frameY;

                string playerName = e.Player?.Name ?? "?";

                for (int dx = 0; dx < data.Width; dx++)
                {
                    for (int dy = 0; dy < data.Height; dy++)
                    {
                        CaptureSnapshot(originX + dx, originY + dy, playerName);
                    }
                }
            }
            else
            {
                CaptureSnapshot(e.X, e.Y, e.Player?.Name ?? "?");
            }
        }

        /// <summary>
        /// Captures chest contents if the tile at (x, y) is part of a chest.
        /// </summary>
        private void CaptureChestIfNeeded(int x, int y, string playerName)
        {
            var tile = Main.tile[x, y];
            if (!tile.active()) return;

            bool isChest = tile.type == TileID.Containers ||
                           tile.type == TileID.Containers2 ||
                           tile.type == TileID.Dressers;
            if (!isChest) return;

            TileObjectData data = null;
            if (tile.type < TileObjectData._data.Count)
            {
                data = TileObjectData._data[tile.type];
            }

            int originX = x;
            int originY = y;

            if (data != null)
            {
                int size = 16 + data.CoordinatePadding;
                int frameX = tile.frameX % (size * data.Width) / size;
                int frameY = tile.frameY % (size * data.Height) / size;
                originX = x - frameX;
                originY = y - frameY;
            }
            else
            {
                if (tile.frameX % 36 != 0) originX--;
                if (tile.frameY % 36 != 0) originY--;
            }

            int chestId = Chest.FindChest(originX, originY);
            if (chestId < 0 || chestId >= Main.chest.Length) return;

            var chest = Main.chest[chestId];
            if (chest == null) return;

            var key = (X: chest.x, Y: chest.y);
            if (_chestHistory.ContainsKey(key)) return;

            var items = new ChestItemSnapshot[40];
            for (int i = 0; i < 40 && i < chest.item.Length; i++)
            {
                var item = chest.item[i];
                if (item != null && item.type > 0)
                {
                    items[i] = new ChestItemSnapshot { Type = item.type, Stack = item.stack, Prefix = item.prefix };
                }
                else
                {
                    items[i] = null;
                }
            }

            _chestHistory.TryAdd(key, new ChestSnapshot
            {
                X = chest.x,
                Y = chest.y,
                Time = DateTime.UtcNow,
                PlayerName = playerName,
                ChestName = chest.name ?? "",
                Items = items
            });
        }

        /// <summary>
        /// Captures sign text if the tile at (x, y) is part of a sign.
        /// </summary>
        private void CaptureSignIfNeeded(int x, int y, string playerName)
        {
            var tile = Main.tile[x, y];
            if (!tile.active()) return;

            bool isSign = tile.type == TileID.Signs ||
                          tile.type == TileID.AnnouncementBox ||
                          tile.type == TileID.Tombstones;
            if (!isSign) return;

            int originX = x;
            int originY = y;
            if (tile.frameX % 36 != 0) originX--;
            if (tile.frameY % 36 != 0) originY--;

            int signIndex = Sign.ReadSign(originX, originY, false);
            if (signIndex < 0 || signIndex >= Main.sign.Length) return;

            var sign = Main.sign[signIndex];
            if (sign == null) return;

            var key = (X: sign.x, Y: sign.y);
            if (_signHistory.ContainsKey(key)) return;

            _signHistory.TryAdd(key, new SignSnapshot
            {
                X = sign.x,
                Y = sign.y,
                Time = DateTime.UtcNow,
                PlayerName = playerName,
                Text = sign.text ?? ""
            });
        }

        /// <summary>
        /// Captures generic TileEntity data (ItemFrame, TrainingDummy, LogicSensor,
        /// DisplayDoll, HatRack, WeaponsRack, FoodPlatter, TeleportationPylon, etc.)
        /// using binary serialization.
        /// </summary>
        private void CaptureTileEntityIfNeeded(int x, int y, string playerName)
        {
            var tile = Main.tile[x, y];
            if (!tile.active()) return;

            var pos = new Point16(x, y);

            if (!TileEntity.ByPosition.TryGetValue(pos, out var entity))
            {
                var offsets = new[] { (0, 0), (-1, 0), (0, -1), (-1, -1), (-2, 0), (0, -2), (-2, -2) };
                foreach (var (dx, dy) in offsets)
                {
                    var testPos = new Point16((short)(x + dx), (short)(y + dy));
                    if (TileEntity.ByPosition.TryGetValue(testPos, out entity))
                    {
                        pos = testPos;
                        break;
                    }
                }
            }

            if (entity == null) return;

            var key = (X: entity.Position.X, Y: entity.Position.Y);
            if (_tileEntityHistory.ContainsKey(key)) return;

            byte[] data;
            using (var ms = new System.IO.MemoryStream())
            using (var writer = new System.IO.BinaryWriter(ms))
            {
                TileEntity.Write(writer, entity, true);
                data = ms.ToArray();
            }

            _tileEntityHistory.TryAdd(key, new TileEntitySnapshot
            {
                X = entity.Position.X,
                Y = entity.Position.Y,
                Time = DateTime.UtcNow,
                PlayerName = playerName,
                Type = entity.type,
                ID = entity.ID,
                Data = data
            });
        }

        /// <summary>
        /// Restores chest contents from a snapshot (recreates the chest if destroyed).
        /// </summary>
        private void RestoreChest(ChestSnapshot snap)
        {
            int chestId = Chest.FindChest(snap.X, snap.Y);

            if (chestId < 0)
            {
                int freeSlot = -1;
                for (int i = 0; i < Main.chest.Length; i++)
                {
                    if (Main.chest[i] == null)
                    {
                        freeSlot = i;
                        break;
                    }
                }

                if (freeSlot < 0)
                {
                    TShock.Log.ConsoleError($"[Rollback] No free chest slot for ({snap.X},{snap.Y})");
                    return;
                }

                chestId = Chest.CreateChest(snap.X, snap.Y, freeSlot);
                if (chestId < 0)
                {
                    TShock.Log.ConsoleError($"[Rollback] Failed to recreate chest at ({snap.X},{snap.Y})");
                    return;
                }
            }

            if (chestId >= Main.chest.Length) return;

            var chest = Main.chest[chestId];
            if (chest == null) return;

            chest.name = snap.ChestName ?? "";

            if (snap.Items != null)
            {
                for (int i = 0; i < snap.Items.Length && i < chest.item.Length; i++)
                {
                    var snapItem = snap.Items[i];
                    if (snapItem != null && snapItem.Type > 0)
                    {
                        var item = new Item();
                        item.SetDefaults(snapItem.Type);
                        item.stack = snapItem.Stack;
                        item.prefix = (byte)snapItem.Prefix;
                        chest.item[i] = item;
                    }
                    else
                    {
                        chest.item[i] = new Item();
                    }
                }
            }

            if (Main.netMode == 2)
            {
                var tile = Main.tile[snap.X, snap.Y];
                int chestType = tile.type;
                int chestStyle = tile.frameX / 36;

                NetMessage.SendData((int)PacketTypes.PlaceChest, -1, -1, null, 0, snap.X, snap.Y + 1, chestStyle, chestId);
                NetMessage.SendData((int)PacketTypes.ChestName, -1, -1, null, chestId, snap.X, snap.Y, 0, 0, 0, 0);

                for (int i = 0; i < 40; i++)
                {
                    NetMessage.SendData((int)PacketTypes.ChestItem, -1, -1, null, chestId, i);
                }
            }
        }

        /// <summary>
        /// Restores sign text from a snapshot (recreates the sign if destroyed).
        /// </summary>
        private void RestoreSign(SignSnapshot snap)
        {
            int signIndex = Sign.ReadSign(snap.X, snap.Y, false);

            if (signIndex < 0)
            {
                signIndex = Sign.ReadSign(snap.X, snap.Y, true);
                if (signIndex < 0)
                {
                    TShock.Log.ConsoleError($"[Rollback] Failed to recreate sign at ({snap.X},{snap.Y})");
                    return;
                }
            }

            if (signIndex >= Main.sign.Length) return;

            var sign = Main.sign[signIndex];
            if (sign == null) return;

            sign.text = snap.Text ?? "";
            sign.x = snap.X;
            sign.y = snap.Y;

            if (Main.netMode == 2)
            {
                NetMessage.SendData(47, -1, -1, null, signIndex, snap.X, snap.Y);
            }
        }

        /// <summary>
        /// Restores generic TileEntity from binary snapshot.
        /// </summary>
        private void RestoreTileEntity(TileEntitySnapshot snap)
        {
            var pos = new Point16(snap.X, snap.Y);

            if (TileEntity.ByPosition.TryGetValue(pos, out var existing))
            {
                using (var ms = new System.IO.MemoryStream(snap.Data))
                using (var reader = new System.IO.BinaryReader(ms))
                {
                    TileEntity.Read(reader, 1);
                }
            }
            else
            {
                TileEntity.PlaceEntityNet(snap.X, snap.Y, snap.Type);
            }

            if (Main.netMode == 2)
            {
                if (TileEntity.ByPosition.TryGetValue(pos, out var entity))
                {
                    NetMessage.SendData(86, -1, -1, null, entity.ID);
                }
            }
        }

        /// <summary>
        /// Captures a snapshot of the tile at (x, y). First edit per tile wins
        /// (oldest state is kept for rollback).
        /// </summary>
        private void CaptureSnapshot(int x, int y, string playerName)
        {
            var key = (X: x, Y: y);

            if (_history.ContainsKey(key)) return;

            var tile = Main.tile[x, y];

            _history.TryAdd(key, new TileSnapshot
            {
                X = x,
                Y = y,
                Time = DateTime.UtcNow,
                PlayerName = playerName,
                IsActive = tile.active(),
                TileType = tile.type,
                WallType = tile.wall,
                LiquidAmount = tile.liquid,
                LiquidType = tile.liquidType(),
                Slope = tile.slope(),
                IsHalfBlock = tile.halfBrick(),
                Color = tile.color(),
                WallColor = tile.wallColor(),
                FrameX = tile.frameX,
                FrameY = tile.frameY,
                HasRedWire = tile.wire(),
                HasBlueWire = tile.wire2(),
                HasGreenWire = tile.wire3(),
                HasYellowWire = tile.wire4(),
                HasActuator = tile.actuator(),
                IsActuated = tile.inActive()
            });

            if (_config.PersistToDisk)
            {
                _pendingFlush.Enqueue((TileSnapshot)_history[key]);
            }
        }

        /// <summary>
        /// Timer tick: prunes expired entries and drains pending snapshots to disk.
        /// </summary>
        private void FlushAndPrune()
        {
            DateTime cutoff = DateTime.UtcNow.AddMinutes(-_config.RetentionMinutes);

            foreach (var key in _history.Where(kv => kv.Value.Time < cutoff).Select(kv => kv.Key).ToList())
            {
                _history.TryRemove(key, out _);
            }

            foreach (var key in _chestHistory.Where(kv => kv.Value.Time < cutoff).Select(kv => kv.Key).ToList())
            {
                _chestHistory.TryRemove(key, out _);
            }

            foreach (var key in _signHistory.Where(kv => kv.Value.Time < cutoff).Select(kv => kv.Key).ToList())
            {
                _signHistory.TryRemove(key, out _);
            }

            foreach (var key in _tileEntityHistory.Where(kv => kv.Value.Time < cutoff).Select(kv => kv.Key).ToList())
            {
                _tileEntityHistory.TryRemove(key, out _);
            }

            if (!_config.PersistToDisk) return;

            var toWrite = new List<TileSnapshot>();
            while (_pendingFlush.TryDequeue(out var snap))
            {
                toWrite.Add(snap);
            }

            if (toWrite.Count > 0)
            {
                try
                {
                    File.AppendAllLines(LogPath, toWrite.Select(s => JsonConvert.SerializeObject(s)));
                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError($"[Rollback] Failed to write log: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// /rollback <radius> <minutes> [player] — restores the earliest known
        /// state of every matching tile.
        /// </summary>
        private void RollbackCommand(CommandArgs args)
        {
            var player = args.Player;

            if (args.Parameters.Count < 2)
            {
                player.SendErrorMessage("Usage: /rollback <radius> <minutes> [player]");
                return;
            }

            if (!float.TryParse(args.Parameters[0], out float radius) || radius <= 0)
            {
                player.SendErrorMessage("Radius must be a number greater than 0.");
                return;
            }

            if (!double.TryParse(args.Parameters[1], out double minutes) || minutes <= 0)
            {
                player.SendErrorMessage("Minutes must be a number greater than 0.");
                return;
            }

            string filterPlayer = args.Parameters.Count > 2
                ? string.Join(" ", args.Parameters.Skip(2))
                : null;

            int playerTileX = player.TileX;
            int playerTileY = player.TileY;
            DateTime cutoff = DateTime.UtcNow.AddMinutes(-minutes);

            var matches = _history.Values
                .Where(s =>
                    s.Time >= cutoff &&
                    Distance(s.X, s.Y, playerTileX, playerTileY) <= radius &&
                    (filterPlayer == null || string.Equals(s.PlayerName, filterPlayer, StringComparison.OrdinalIgnoreCase))
                )
                .ToList();

            if (matches.Count == 0)
            {
                player.SendErrorMessage("No tracked changes match those filters.");
                return;
            }

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;

            foreach (var snap in matches)
            {
                Main.tile[snap.X, snap.Y].active(snap.IsActive);
                Main.tile[snap.X, snap.Y].type = snap.TileType;
                Main.tile[snap.X, snap.Y].wall = snap.WallType;
                Main.tile[snap.X, snap.Y].liquid = snap.LiquidAmount;
                Main.tile[snap.X, snap.Y].liquidType((int)snap.LiquidType);
                Main.tile[snap.X, snap.Y].ClearSlope();
                Main.tile[snap.X, snap.Y].halfBrick(snap.IsHalfBlock);
                Main.tile[snap.X, snap.Y].slope(snap.Slope);
                Main.tile[snap.X, snap.Y].color(snap.Color);
                Main.tile[snap.X, snap.Y].wallColor(snap.WallColor);
                Main.tile[snap.X, snap.Y].frameX = snap.FrameX;
                Main.tile[snap.X, snap.Y].frameY = snap.FrameY;
                Main.tile[snap.X, snap.Y].wire(snap.HasRedWire);
                Main.tile[snap.X, snap.Y].wire2(snap.HasBlueWire);
                Main.tile[snap.X, snap.Y].wire3(snap.HasGreenWire);
                Main.tile[snap.X, snap.Y].wire4(snap.HasYellowWire);
                Main.tile[snap.X, snap.Y].actuator(snap.HasActuator);
                Main.tile[snap.X, snap.Y].inActive(snap.IsActuated);

                if (snap.X < minX) minX = snap.X;
                if (snap.X > maxX) maxX = snap.X;
                if (snap.Y < minY) minY = snap.Y;
                if (snap.Y > maxY) maxY = snap.Y;
            }

            var restoredCoords = new HashSet<(int, int)>(matches.Select(s => (s.X, s.Y)));
            for (int x = minX - 1; x <= maxX + 1; x++)
            {
                for (int y = minY - 1; y <= maxY + 1; y++)
                {
                    if (!restoredCoords.Contains((x, y)))
                    {
                        WorldGen.SquareTileFrame(x, y, true);
                    }
                }
            }

            const int maxChunk = 40;
            for (int cx = minX - 1; cx <= maxX + 1; cx += maxChunk)
            {
                int chunkEndX = Math.Min(cx + maxChunk - 1, maxX + 1);
                int chunkWidth = chunkEndX - cx + 1;

                for (int cy = minY - 1; cy <= maxY + 1; cy += maxChunk)
                {
                    int chunkEndY = Math.Min(cy + maxChunk - 1, maxY + 1);
                    int chunkHeight = chunkEndY - cy + 1;

                    int chunkCenterX = cx + chunkWidth / 2;
                    int chunkCenterY = cy + chunkHeight / 2;
                    byte chunkSize = (byte)Math.Min(255, Math.Max(chunkWidth, chunkHeight) + 1);

                    TSPlayer.All.SendTileSquareCentered(chunkCenterX, chunkCenterY, chunkSize);
                }
            }

            foreach (var coord in restoredCoords)
            {
                _history.TryRemove(coord, out _);
            }

            var chestRestored = new HashSet<(int, int)>();
            foreach (var coord in restoredCoords)
            {
                if (_chestHistory.TryGetValue(coord, out var chestSnap))
                {
                    if (chestRestored.Add((chestSnap.X, chestSnap.Y)))
                    {
                        RestoreChest(chestSnap);
                        _chestHistory.TryRemove((chestSnap.X, chestSnap.Y), out _);
                    }
                }
            }

            var signsRestored = 0;
            foreach (var coord in restoredCoords)
            {
                if (_signHistory.TryGetValue(coord, out var signSnap))
                {
                    RestoreSign(signSnap);
                    _signHistory.TryRemove(coord, out _);
                    signsRestored++;
                }
            }

            var entitiesRestored = 0;
            foreach (var coord in restoredCoords)
            {
                if (_tileEntityHistory.TryGetValue(coord, out var teSnap))
                {
                    RestoreTileEntity(teSnap);
                    _tileEntityHistory.TryRemove(coord, out _);
                    entitiesRestored++;
                }
            }

            player.SendSuccessMessage($"Reverted {matches.Count} tiles within {radius} blocks over the last {minutes} minutes.");
            if (chestRestored.Count > 0)
            {
                player.SendSuccessMessage($"Restored contents of {chestRestored.Count} chest(s).");
            }
            if (signsRestored > 0)
            {
                player.SendSuccessMessage($"Restored {signsRestored} sign(s).");
            }
            if (entitiesRestored > 0)
            {
                player.SendSuccessMessage($"Restored {entitiesRestored} tile entit(y/ies).");
            }
            TShock.Log.ConsoleInfo($"[Rollback] {player.Name} reverted {matches.Count} tiles near ({playerTileX},{playerTileY}).");
        }

        private static double Distance(int x1, int y1, int x2, int y2)
        {
            double dx = x1 - x2;
            double dy = y1 - y2;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
