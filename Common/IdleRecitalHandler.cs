using AriaVault.PRT;
using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ModLoader;

namespace AriaVault.Common
{
    /// <summary>
    /// Implemented by <see cref="ModItem"/> instruments that support the 5-minute (18,000 tick) idle recital easter egg.
    /// </summary>
    public interface IIdleRecitalInstrument
    {
        /// <summary>
        /// Whether this instrument can currently enter idle recital (e.g., not silenced, not in active combat/domain).
        /// </summary>
        bool CanStartIdleRecital(Player player) => true;

        /// <summary>
        /// Returns the music slot ID to play during the idle recital, or -1 to leave BGM unchanged.
        /// </summary>
        int GetRecitalMusicSlot(Player player) => -1;

        /// <summary>
        /// BPM used for ambient note particles spawned during recital.
        /// </summary>
        float RecitalBPM => 108f;

        /// <summary>
        /// Called every 60 TPS tick while the idle recital is active.
        /// </summary>
        void OnIdleRecitalTick(Player player, int recitalTicks) { }

        /// <summary>
        /// Called when the idle recital ends due to player input or item switch.
        /// </summary>
        void OnIdleRecitalEnd(Player player) { }
    }

    /// <summary>
    /// Tracks consecutive idle ticks (18,000 ticks = 5 minutes at 60 TPS) when holding an <see cref="IIdleRecitalInstrument"/>.
    /// </summary>
    public class IdleRecitalHandler : ModPlayer
    {
        public const int DefaultRecitalThresholdTicks = 18000;

        /// <summary>
        /// Allows debug/test overrides without hardcoding magic numbers across mods.
        /// </summary>
        public static int RecitalThresholdTicks { get; set; } = DefaultRecitalThresholdTicks;

        public int IdleTicks { get; private set; }
        public int RecitalTicks { get; private set; }
        public bool IsReciting { get; private set; }
        private int _lastHeldItemType = -1;

        public override void ResetEffects() {
            if (Player.dead || !Player.active) {
                StopRecital();
                IdleTicks = 0;
            }
        }

        public override void PostUpdate() {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) {
                return;
            }

            Item held = Player.HeldItem;
            IIdleRecitalInstrument instrument = held?.ModItem as IIdleRecitalInstrument;

            if (instrument == null || held.type != _lastHeldItemType || !instrument.CanStartIdleRecital(Player)) {
                _lastHeldItemType = held?.type ?? -1;
                StopRecital();
                IdleTicks = 0;
                return;
            }

            bool hasInput = Player.controlLeft || Player.controlRight || Player.controlUp || Player.controlDown ||
                            Player.controlJump || Player.controlUseItem || Player.controlUseTile ||
                            Player.controlHook || Player.controlMount || Player.itemAnimation > 0 ||
                            Math.Abs(Player.velocity.X) > 0.05f || Math.Abs(Player.velocity.Y) > 0.05f;

            if (hasInput) {
                StopRecital();
                IdleTicks = 0;
                return;
            }

            IdleTicks++;
            if (IdleTicks >= RecitalThresholdTicks) {
                IsReciting = true;
                RecitalTicks++;
                instrument.OnIdleRecitalTick(Player, RecitalTicks);

                if (RecitalTicks % 24 == 0 && Main.netMode != Terraria.ID.NetmodeID.Server) {
                    Vector2 spawnPos = Player.Center + new Vector2(Main.rand.NextFloat(-24f, 24f), Main.rand.NextFloat(-28f, -8f));
                    Vector2 vel = new Vector2(Main.rand.NextFloat(-0.35f, 0.35f), Main.rand.NextFloat(-1.1f, -0.5f));
                    RhythmPRT note = PRTLoader.NewParticle<RhythmPRT>(spawnPos, vel, new Color(255, 220, 140), Main.rand.NextFloat(0.45f, 0.75f));
                    if (note != null) {
                        note.BPM = instrument.RecitalBPM;
                        note.Lifetime = 75;
                    }
                }
            }
        }

        private void StopRecital() {
            if (IsReciting) {
                if (Player.HeldItem?.ModItem is IIdleRecitalInstrument instrument) {
                    instrument.OnIdleRecitalEnd(Player);
                }
                IsReciting = false;
                RecitalTicks = 0;
            }
        }

        public override void Unload() {
            RecitalThresholdTicks = DefaultRecitalThresholdTicks;
        }
    }
}
