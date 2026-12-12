using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace AriaVault.PRT
{
    /// <summary>
    /// Particle used for Requiem domain boundary note streams and long.MaxValue overload RGB glitch shards.
    /// High-FPS safe and pooled via <see cref="CanPool"/>.
    /// </summary>
    public class DomainGlitchPRT : BasePRT
    {
        public override string Texture => PrismStreakPRT.StarTexture;

        public override bool CanPool => true;

        /// <summary>
        /// 0 = domain ring note stream, 1 = RGB chromatic overload shard.
        /// </summary>
        public int Variant {
            get => (int)ai[0];
            set => ai[0] = value;
        }

        public float GlitchSpread {
            get => ai[1];
            set => ai[1] = value;
        }

        public override void SetProperty() {
            PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
            ShouldKillWhenOffScreen = false;
            if (Lifetime < 0) {
                Lifetime = 45;
            }
            Origin = TexValue.Size() * 0.5f;
            Opacity = 1f;
        }

        // All per-instance fields, including ai, Time and Lifetime, are reset by BasePRT.
        public override void AI() {
            float t = MathHelper.Clamp(LifetimeCompletion, 0f, 1f);
            if (Variant == 1) {
                Velocity *= 0.94f;
                Rotation += 0.14f;
                Opacity = 1f - t * t;
            }
            else {
                Velocity *= 0.98f;
                Rotation += 0.04f;
                Opacity = MathF.Min(1f, Time / 3f) * (1f - t * t);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch) {
            if (Variant == 1) {
                PrismStreakPRT.DrawStreak(spriteBatch, this, 112f,
                    GlitchSpread > 0f ? GlitchSpread : 5f, 1.25f);
            }
            else {
                float pulse = 1f + 0.38f * RhythmPRT.BeatPulse(Main.GlobalTimeWrappedHourly, 132f);
                PrismStreakPRT.DrawStreak(spriteBatch, this, 56f, 0f, pulse);
            }
            return false;
        }
    }
}
