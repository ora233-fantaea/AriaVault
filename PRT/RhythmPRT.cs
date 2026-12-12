using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace AriaVault.PRT
{
    /// <summary>
    /// Base particle class synchronized to a musical BPM metronome using <see cref="Main.GlobalTimeWrappedHourly"/>.
    /// High-FPS safe: visual pulse is computed purely from global time without mutating state in Draw.
    /// </summary>
    public class RhythmPRT : BasePRT
    {
        public override string Texture => "AriaVault/Assets/Light";

        /// <summary>
        /// Beats per minute used for the visual metronome pulse.
        /// </summary>
        public float BPM = 120f;

        /// <summary>
        /// Amplitude of the scale pulse on each beat.
        /// </summary>
        public float BeatPulseAmplitude = 0.28f;

        /// <summary>
        /// Optional angular velocity applied at 60 TPS in <see cref="AI"/>.
        /// </summary>
        public float AngularVelocity;

        public override void SetProperty() {
            PRTDrawMode = PRTDrawModeEnum.AdditiveBlend;
            ShouldKillWhenOffScreen = true;
            if (Lifetime < 0) {
                Lifetime = 90;
            }
            Origin = TexValue != null ? TexValue.Size() * 0.5f : Vector2.Zero;
        }

        public override void AI() {
            Velocity *= 0.97f;
            Rotation += AngularVelocity;
            float t = LifetimeCompletion;
            Opacity = t < 0.15f ? t / 0.15f : 1f - MathHelper.Clamp((t - 0.5f) / 0.5f, 0f, 1f);
        }

        /// <summary>
        /// Computes a [0, 1] beat envelope from <see cref="Main.GlobalTimeWrappedHourly"/> and <see cref="BPM"/>.
        /// </summary>
        public float GetBeatPulse() => BeatPulse(Main.GlobalTimeWrappedHourly, BPM);

        /// <summary>Sample the same cubic beat envelope from a caller-supplied clock in seconds.</summary>
        public static float BeatPulse(float seconds, float bpm, float phaseBeats = 0f) {
            float beats = seconds * (bpm > 0f ? bpm / 60f : 2f) + phaseBeats;
            float remaining = 1f - (beats - MathF.Floor(beats));
            return remaining * remaining * remaining;
        }

        public override bool PreDraw(SpriteBatch spriteBatch) {
            if (TexValue == null) {
                return false;
            }
            float pulseScale = Scale * (1f + GetBeatPulse() * BeatPulseAmplitude);
            spriteBatch.Draw(
                TexValue,
                Position - Main.screenPosition,
                null,
                Color * Opacity,
                Rotation,
                Origin,
                pulseScale,
                SpriteEffects.None,
                0f
            );
            return false;
        }
    }
}
