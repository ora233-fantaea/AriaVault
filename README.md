# AriaVault

AriaVault is a trimmed fork of InnoVault for tModLoader.

## Sprite materials (1.1.0)

Enable **Sprite Materials → Enable material lighting** in AriaVault's client
settings. This option defaults to on. Only sprites that explicitly call
`AriaVault.Graphics.Materials.SpriteMaterialRenderer` use the effect.

1. Check `SpriteMaterialRenderer.IsReady` before sampling. Use a world-space
   pivot, the exact sprite origin in pixels, rotation in radians, uniform scale
   and the same flip flags as the original draw.
2. `SurfaceLighting.Sample` takes those arguments followed by the unscaled
   texture size, a profile (`WarmSteel` or `DarkSilver`) and a local RGB accent
   (0–0.3). It samples the lower-left and upper-right of a diagonal sprite,
   estimates light direction from the local brightness gradient and applies
   global brightness once. For other layouts supply a `SurfaceLighting` value
   with custom endpoint lights and direction. The accent affects the surface
   only and does not emit light into the world.
3. Pass the texture, pivot, origin, rotation, scale, flips, premultiplied white
   or fade tint and lighting to `SpriteMaterialRenderer.TryDraw`. If it returns
   false, issue the original draw with its original tint. Keep overlay,
   afterimage and additive passes separate. This API takes a complete texture,
   uses the active world batch matrix and subtracts the camera position once.

The single-pass pixel shader estimates normals and roughness from pixel
neighbours and palette by default. An optional same-size raw surface texture
overrides that estimate. RG encode tangent normal XY from −1…1 into 0…1
(right, down), B encodes roughness, and A encodes metallic. Use alpha byte 1
for nonmetals in PNG files because the tML raw image converter clears RGB
when alpha is zero. Avoid premultiplying data channels.

Each successful call temporarily switches the sprite batch. Reserve it for
featured sprites, not individual particles. The renderer declines custom
effects and depth/texture sorted batches. To rebuild the bundled effect with
the Windows SDK, run `fxc /T fx_2_0 /Fo Assets\Effects\AriaPBR.fxc Assets\Effects\AriaPBR.fx`
from the AriaVault root.

## Prismatic sparks

Use `AriaVault.PRT` and `Microsoft.Xna.Framework`. Spawn once on a client during gameplay. Configure the returned particle immediately and drop the reference before the pool reuses it.

```csharp
var spark = PRTLoader.NewParticle<PrismStreakPRT>(
    position, velocity, new Color(255, 180, 80), 0.9f);
spark.Lifetime = 30;
spark.TailLength = 110f;
spark.Split = 4f;
spark.Drag = 0.94f;
```

- Use a nonzero color alpha for additive rendering. The star follows the velocity angle plus `Rotation`.
- `TailLength` caps the wake in world pixels before scaling. It shortens as the particle slows. At rest only the star remains.
- `Split` offsets the two color fringes in world pixels. Its default of zero skips both draws.
- `RhythmPRT.BeatPulse(seconds, bpm, phaseBeats)` returns a cubic envelope. The peak is 1 on the beat and 0.125 half a beat later. The optional phase offset defaults to zero.
- `DomainGlitchPRT` uses the same renderer for its 132 BPM perimeter stream and overload shards. Its existing `Variant` and `GlitchSpread` controls remain available.

The bundled PrismStar and PrismTrail masks use the project's existing CathedralStarburst and CrimsonBloodSlashCone artwork. Both load from AriaVault's own assets.

## Upstream InnoVault

**InnoVault** is a lightweight **API** mod that provides simple code support for community developers.

Currently, it includes basic library implementations for the [Particle System](https://innovault.wiki/en/content/prt/), [Tile Processor system](https://innovault.wiki/en/content/tile-processor/), [UI System](https://innovault.wiki/en/content/ui-handle/), [NBT Save or Load](https://innovault.wiki/en/persistence/save-content/), and more.

You can use it to achieve various effects without having to build everything from scratch.

## Reporting a Vulnerability

If you discover a vulnerability in InnoVault, please report it by contacting the project maintainers via [InnoVault GitHub Issues](https://github.com/hocha113/InnoVault/issues). Provide as much detail as possible, including steps to reproduce the vulnerability if applicable.

You can expect an initial response within 72 hours of reporting the issue. Security updates addressing critical vulnerabilities will be released as soon as possible, while minor issues may be resolved in future updates. You will be informed about the status of your report, whether it is accepted or declined, and any subsequent actions.

## Additional Information

For more information, visit the following resources:

- **[InnoVault GitHub Repository](https://github.com/hocha113/InnoVault)** for source code and project updates.
- **[InnoVault Wiki](https://innovault.wiki)** for API documentation, reading paths, and usage guides (Simplified Chinese and English). The [legacy GitHub Wiki](https://github.com/hocha113/InnoVault/wiki) is archived.
- **[InnoVault Example Mod Repository](https://github.com/hocha113/InnoVaultExample)** for practical examples of how to use InnoVault’s APIs, including the English annotated version: **[InnoVault Example English Annotated Version](https://github.com/hocha113/InnoVaultExample/tree/en_annotation)**.
