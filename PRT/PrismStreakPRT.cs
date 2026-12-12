using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace AriaVault.PRT
{
    /// <summary>
    /// Velocity-aligned spark with a tapered wake and optional chromatic fringes.
    /// Scale 1 gives a 96 px star. Rotation is relative to the direction of travel.
    /// </summary>
    public sealed class PrismStreakPRT : BasePRT
    {
        internal const string StarTexture = "AriaVault/Assets/PrismStar";
        public override string Texture => StarTexture;
        public override bool CanPool => true;

        /// <summary>Maximum wake length in world pixels before Scale. Zero disables the wake.</summary>
        public float TailLength = 120f;
        /// <summary>Maximum perpendicular separation in world pixels. Zero disables color splitting.</summary>
        public float Split;
        /// <summary>Velocity retained per simulation tick.</summary>
        public float Drag = 0.94f;

        public override void Reset() {
            base.Reset();
            TailLength = 120f;
            Split = 0f;
            Drag = 0.94f;
        }

        public override void SetProperty() {
            PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
            if (Lifetime < 0) Lifetime = 24;
            Opacity = 1f;
            Origin = TexValue.Size() * 0.5f;
        }

        public override void AI() {
            Velocity *= Drag;
            float t = MathHelper.Clamp(LifetimeCompletion, 0f, 1f);
            Opacity = 1f - t * t;
        }

        public override bool PreDraw(SpriteBatch spriteBatch) {
            DrawStreak(spriteBatch, this, TailLength, Split, 1f);
            return false;
        }

        // Runs inside the loader's additive bucket. No extra batches, history buffers or RNG.
        internal static void DrawStreak(SpriteBatch batch, BasePRT particle, float tailLength,
            float split, float pulse) {
            float size = particle.Scale * pulse;
            float opacity = MathHelper.Clamp(particle.Opacity, 0f, 1f);
            if (size <= 0f || opacity <= 0f) return;

            Vector2 head = particle.Position - Main.screenPosition;
            float speed = particle.Velocity.Length();
            Vector2 axis = speed > 0.001f ? particle.Velocity / speed : Vector2.UnitX;
            float angle = axis.ToRotation();
            Color tint = particle.Color;
            // BlendState.Additive uses SourceAlpha. Apply the envelope once, only to alpha.
            tint.A = (byte)(tint.A * opacity);
            float length = MathF.Min(tailLength, speed * 17f) * size;
            if (length > 1f) {
                Texture2D trail = VaultAsset.PrismTrail.Value;
                Vector2 origin = new Vector2(0f, trail.Height * 0.5f);
                Vector2 scale = new Vector2(length / trail.Width, 0.18f * length / trail.Height);
                float backward = angle + MathHelper.Pi;
                if (split > 0f) {
                    float flicker = 0.75f + 0.25f * MathF.Sin(particle.Time * 1.7f + angle * 5f);
                    Vector2 fringe = new Vector2(-axis.Y, axis.X) * (split * flicker * opacity);
                    byte alpha = (byte)(tint.A * 0.65f);
                    batch.Draw(trail, head + fringe, null, new Color(255, 39, 73, (int)alpha),
                        backward, origin, scale, SpriteEffects.None, 0f);
                    batch.Draw(trail, head - fringe, null, new Color(50, 196, 255, (int)alpha),
                        backward, origin, scale, SpriteEffects.None, 0f);
                }
                batch.Draw(trail, head, null, tint, backward, origin, scale, SpriteEffects.None, 0f);
            }

            Texture2D star = particle.TexValue;
            Vector2 rays = new Vector2(96f / star.Width, 60f / star.Height) * size;
            batch.Draw(star, head, null, tint, angle + particle.Rotation, particle.Origin,
                rays, SpriteEffects.None, 0f);
            Color core = Color.Lerp(tint, Color.White, 0.8f);
            core.A = tint.A;
            batch.Draw(star, head, null, core, angle + particle.Rotation, particle.Origin,
                rays * 0.48f, SpriteEffects.None, 0f);
        }
    }
}
