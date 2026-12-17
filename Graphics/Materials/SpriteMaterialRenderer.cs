using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;

namespace AriaVault.Graphics.Materials
{
    /// <summary>在已开启的世界精灵批次中，以单个材质通道绘制一张完整贴图。</summary>
    public static class SpriteMaterialRenderer
    {
        /// <summary>关闭时所有调用直接返回 false，供调用方使用原有绘制路径。</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>客户端材质已启用且着色器可用时为真，调用方可据此跳过不必要的光照采样。</summary>
        public static bool IsReady => TryGetPass(out _);

        private static MaterialPass pass;
#if DEBUG
        private static bool loggedDraw;
#endif

        // IVaultLoader 在客户端 PostSetupContent 加载资源。Effect 由模组资源库持有和释放。
        private sealed class MaterialPass : IVaultLoader
        {
            private Asset<Effect> asset;
            public Effect Shader;
            public EffectParameter Surface, Basis, LightStart, LightEnd, LightDirection, AccentColor;

            public void LoadAsset() {
                try {
                    asset = VaultMod.Instance.Assets.Request<Effect>("Assets/Effects/AriaPBR", AssetRequestMode.AsyncLoad);
                    pass = this;
                }
                catch (Exception ex) {
                    Disable(ex);
                }
            }

            // 仅在主线程首次确认异步加载完成后读取 Value 和缓存参数，绘制路径不等待资源。
            public bool TryInitialize() {
                if (!asset.IsLoaded) {
                    return false;
                }
                Shader = asset.Value;
                if (Shader.Techniques.Count != 1 || Shader.CurrentTechnique.Passes.Count != 1) {
                    throw new InvalidOperationException("AriaPBR requires one technique with one pass.");
                }
                Surface = Require("Surface");
                Basis = Require("Basis");
                LightStart = Require("LightStart");
                LightEnd = Require("LightEnd");
                LightDirection = Require("LightDirection");
                AccentColor = Require("AccentColor");
                return !Shader.IsDisposed;
            }

            private EffectParameter Require(string name) => Shader.Parameters[name]
                ?? throw new InvalidOperationException($"Missing AriaPBR parameter '{name}'.");

            public void UnLoadData() {
                pass = null;
                asset = null;
                Shader = null;
                Surface = Basis = LightStart = LightEnd = LightDirection = AccentColor = null;
                Enabled = true;
#if DEBUG
                loggedDraw = false;
#endif
            }
        }

        private static bool TryGetPass(out MaterialPass material) {
            material = pass;
            if (!Enabled || Main.dedServ || !Program.IsMainThread || material == null) {
                return false;
            }
            if (material.Shader != null) {
                return !material.Shader.IsDisposed;
            }
            try {
                return material.TryInitialize();
            }
            catch (Exception ex) {
                Disable(ex);
                return false;
            }
        }

        private static void Disable(Exception ex) {
            // 本次加载期间停止尝试，避免每帧重复抛出相同异常。
            pass = null;
            VaultMod.Instance.Logger.Warn("AriaPBR disabled until reload. Falling back to sprite drawing.", ex);
        }

        /// <summary>
        /// 在世界坐标绘制精灵。tint 使用白色或预乘过透明度的淡出色，无需再次乘光照。
        /// 可选的同尺寸 surfaceMap 以 RG 存储编码到 [0,1] 的切线空间法线 XY，B 为粗糙度，A 为金属度。
        /// 数据 PNG 中的零金属度必须编码为 A = 1/255，避免转换为 rawimg 时清除全透明像素的 RGB 数据。
        /// 返回 false 时由调用方按原方式绘制。
        /// </summary>
        public static bool TryDraw(Texture2D texture, Vector2 worldPosition, Vector2 origin, float rotation,
            float scale, SpriteEffects effects, Color tint, in SurfaceLighting lighting, Texture2D surfaceMap = null) {
            if (!TryGetPass(out MaterialPass material)
                || texture == null || texture.IsDisposed || !float.IsFinite(scale) || scale <= 0f
                || !float.IsFinite(rotation) || !float.IsFinite(worldPosition.X) || !float.IsFinite(worldPosition.Y)
                || !float.IsFinite(origin.X) || !float.IsFinite(origin.Y)) {
                return false;
            }
            if (surfaceMap != null && (surfaceMap.IsDisposed || surfaceMap.Width != texture.Width
                || surfaceMap.Height != texture.Height || surfaceMap.GraphicsDevice != texture.GraphicsDevice)) {
                return false;
            }

            SpriteBatch sb = Main.spriteBatch;
            if (sb == null || sb.IsDisposed || sb.GraphicsDevice != texture.GraphicsDevice
                || sb.GraphicsDevice != material.Shader.GraphicsDevice) {
                return false;
            }
            SpriteBatchState state = sb.Capture();
            // 拆开按纹理或深度排序的批次会改变精灵遮挡顺序。
            if (!state.IsValid || state.Effect != null
                || state.SortMode is not (SpriteSortMode.Immediate or SpriteSortMode.Deferred)) {
                return false;
            }

            bool submitted = false;
            try {
                (float sin, float cos) = MathF.SinCos(rotation);
                material.Surface.SetValue(new Vector4(1f / texture.Width, 1f / texture.Height,
                    (float)lighting.Profile, surfaceMap == null ? 0f : 1f));
                material.Basis.SetValue(new Vector4(cos, sin,
                    (effects & SpriteEffects.FlipHorizontally) != 0 ? -1f : 1f,
                    (effects & SpriteEffects.FlipVertically) != 0 ? -1f : 1f));
                material.LightStart.SetValue(lighting.LightStart);
                material.LightEnd.SetValue(lighting.LightEnd);
                material.LightDirection.SetValue(lighting.LightDirection);
                material.AccentColor.SetValue(lighting.AccentColor);

                GraphicsDevice gd = sb.GraphicsDevice;
                Texture texture0 = gd.Textures[0], texture1 = gd.Textures[1];
                SamplerState sampler0 = gd.SamplerStates[0], sampler1 = gd.SamplerStates[1];
                BlendState blend = gd.BlendState;
                DepthStencilState depth = gd.DepthStencilState;
                RasterizerState rasterizer = gd.RasterizerState;
                try {
                    sb.End();
                    sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                        state.DepthStencil, state.Rasterizer, material.Shader, state.Matrix);
                    gd.Textures[1] = surfaceMap ?? texture;
                    gd.SamplerStates[1] = SamplerState.PointClamp;
                    // FNA 在 Draw 时绑定 s0 并自动应用唯一的 Pass。
                    sb.Draw(texture, worldPosition - Main.screenPosition, null, tint, rotation, origin, scale, effects, 0f);
                    submitted = true;
                }
                finally {
                    try {
                        sb.Restart(in state);
                    }
                    finally {
                        // Immediate 的 Begin 会改写采样器，Deferred 的 Begin 不会立即恢复设备状态。
                        gd.Textures[0] = texture0;
                        gd.Textures[1] = texture1;
                        gd.SamplerStates[0] = sampler0;
                        gd.SamplerStates[1] = sampler1;
                        gd.BlendState = blend;
                        gd.DepthStencilState = depth;
                        gd.RasterizerState = rasterizer;
                    }
                }
            }
            catch (Exception ex) {
                Disable(ex);
                // 若仅恢复状态时出错，已经提交的精灵不能再叠画一次。
                return submitted;
            }
#if DEBUG
            if (!loggedDraw) {
                loggedDraw = true;
                VaultMod.Instance.Logger.Info($"AriaPBR first draw succeeded (profile={lighting.Profile}, surfaceMap={surfaceMap != null}).");
            }
#endif
            return true;
        }
    }
}
