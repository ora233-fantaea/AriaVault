using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace AriaVault.Graphics.Materials
{
    /// <summary>沿精灵对角线采样的环境光，以及朝向光源的世界空间方向。Y 向下，Z 朝向观察者。</summary>
    public readonly struct SurfaceLighting
    {
        public const float WarmSteel = 0f;
        public const float DarkSilver = 1f;

        public readonly float Profile;
        public readonly Vector3 LightStart;
        public readonly Vector3 LightEnd;
        public readonly Vector3 LightDirection;
        public readonly Vector3 AccentColor;

        /// <summary>自定义采样值已包含全局亮度。局部补光只作用于受光面。</summary>
        public SurfaceLighting(float profile, Vector3 lightStart, Vector3 lightEnd, Vector3 lightDirection, Vector3 accentColor) {
            Profile = profile;
            LightStart = lightStart;
            LightEnd = lightEnd;
            LightDirection = lightDirection.LengthSquared() > 1e-6f ? Vector3.Normalize(lightDirection) : Vector3.UnitZ;
            AccentColor = accentColor;
        }

        /// <summary>worldPosition 为世界坐标下的绘制支点，origin、textureSize 使用缩放前的像素单位。</summary>
        public static SurfaceLighting Sample(Vector2 worldPosition, Vector2 origin, float rotation, float scale,
            SpriteEffects effects, Vector2 textureSize, float profile, Vector3 accentColor) {
            var (sin, cos) = MathF.SinCos(rotation);
            Vector2 axisX = new Vector2(cos, sin) * scale;
            Vector2 axisY = new Vector2(-sin, cos) * scale;

            // SpriteBatch 翻转纹理坐标，支点仍相对于绘制矩形左上角。
            Vector2 WorldAt(float u, float v) {
                if ((effects & SpriteEffects.FlipHorizontally) != 0)
                    u = 1f - u;
                if ((effects & SpriteEffects.FlipVertically) != 0)
                    v = 1f - v;
                return worldPosition + axisX * (u * textureSize.X - origin.X) + axisY * (v * textureSize.Y - origin.Y);
            }

            Vector2 start = WorldAt(0.20f, 0.80f);
            Vector2 end = WorldAt(0.77f, 0.28f);
            float brightness = Lighting.GlobalBrightness;
            Vector3 lightStart = Lighting.GetSubLight(start) * brightness;
            Vector3 lightEnd = Lighting.GetSubLight(end) * brightness;

            // 刃部附近的亮度差驱动主光。保留左上方基准，避免平光或微弱噪声引起方向跳变。
            Vector2 dx = new Vector2(24f, 0f);
            Vector2 dy = new Vector2(0f, 24f);
            Vector3 luma = new Vector3(0.2126f, 0.7152f, 0.0722f) * brightness;
            Vector2 gradient = new Vector2(
                Vector3.Dot(Lighting.GetSubLight(end + dx) - Lighting.GetSubLight(end - dx), luma),
                Vector3.Dot(Lighting.GetSubLight(end + dy) - Lighting.GetSubLight(end - dy), luma));
            gradient *= 1.4f / MathF.Sqrt(1f + 4f * gradient.LengthSquared());
            Vector3 direction = new Vector3(-0.56f + gradient.X, -0.68f + gradient.Y, 0.92f);
            return new SurfaceLighting(profile, lightStart, lightEnd, direction, accentColor);
        }
    }
}
