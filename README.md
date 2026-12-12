# AriaVault

AriaVault is a trimmed fork of InnoVault for tModLoader.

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
