using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace AriaVault.Graphics.Materials
{
    /// <summary>本地精灵材质设置，修改后立即生效。</summary>
    public sealed class SurfaceMaterialConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        [DefaultValue(true)]
        public bool EnableSpriteMaterials = true;

        public override void OnChanged() {
            SpriteMaterialRenderer.Enabled = EnableSpriteMaterials;
        }
    }
}
