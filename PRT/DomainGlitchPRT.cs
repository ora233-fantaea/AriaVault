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
        public override string Texture => "AriaVault/Assets/Light";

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
            Origin = TexValue != null ? TexValue.Size() * 0.5f : Vector2.Zero;
        }

        public override void Reset() {
            ai[0] = 0f;
            ai[1] = 0f;
            ai[2] = 0f;
            Opacity = 1f;
            Rotation = 0f;
        }

        public override void AI() {
            if (Variant == 1) {
                Velocity *= 0.94f;
                Rotation += 0.14f;
            }
            else {
                Velocity *= 0.98f;
                Rotation += 0.04f;
            }
            Opacity = 1f - LifetimeCompletion;
        }

        public override bool PreDraw(SpriteBatch spriteBatch) {
            if (TexValue == null) {
                return false;
            }

            Vector2 drawPos = Position - Main.screenPosition;
            if (Variant == 1) {
                float jitter = MathF.Sin(Main.GlobalTimeWrappedHourly * 48f + Position.X * 0.1f) * (GlitchSpread > 0f ? GlitchSpread : 5f);
                Vector2 offset = new Vector2(jitter, -jitter * 0.4f);
                float alpha = Opacity * 0.85f;
                spriteBatch.Draw(TexValue, drawPos + offset, null, new Color(255, 50, 80, 0) * alpha, Rotation, Origin, Scale * 1.1f, SpriteEffects.None, 0f);
                spriteBatch.Draw(TexValue, drawPos - offset, null, new Color(60, 210, 255, 0) * alpha, Rotation, Origin, Scale * 1.1f, SpriteEffects.None, 0f);
                spriteBatch.Draw(TexValue, drawPos, null, Color * Opacity, Rotation, Origin, Scale, SpriteEffects.None, 0f);
            }
            else {
                spriteBatch.Draw(TexValue, drawPos, null, Color * Opacity, Rotation, Origin, Scale, SpriteEffects.None, 0f);
            }
            return false;
        }
    }
}
