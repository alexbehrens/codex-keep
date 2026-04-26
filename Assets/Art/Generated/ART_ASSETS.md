# Generated Medieval RTS Art

These atlases were generated with the built-in imagegen tool for the low-poly medieval RTS prototype.

## Atlases

- `medieval-rts-terrain-resource-atlas.png`
  - Grid: 4 x 4
  - Use: materials and texture references for grass, dirt, roads, rocks, roofs, wood, foliage, and ore.
- `medieval-rts-terrain-resource-dark-fantasy-v2.png`
  - Grid: 4 x 4
  - Use: moodier cozy pixel-fantasy/dark-fantasy replacement for terrain and resource materials.
- `medieval-rts-units-buildings-atlas.png`
  - Grid: 4 x 4
  - Use: unit/building sprite crops or visual reference for replacing primitive placeholders.
- `medieval-rts-units-buildings-dark-fantasy-v2.png`
  - Grid: 4 x 4
  - Use: moodier cozy pixel-fantasy/dark-fantasy replacement for unit/building sprites.
- `medieval-rts-ui-icons-atlas.png`
  - Grid: 6 x 4
  - Use: command buttons, resource counters, status icons, pause/restart/victory/defeat.
- `medieval-rts-ui-icons-dark-fantasy-v2.png`
  - Grid: 6 x 4
  - Use: moodier cozy pixel-fantasy/dark-fantasy replacement for command and status icons.
- `medieval-rts-vfx-decals-atlas.png`
  - Grid: 5 x 4
  - Use: projectiles, hits, gathering bursts, repair glow, construction effects, selection/rally markers.
- `medieval-rts-vfx-decals-dark-fantasy-v2.png`
  - Grid: 5 x 4
  - Use: moodier cozy pixel-fantasy/dark-fantasy replacement for VFX, decals, and status markers.

## Unity Import Notes

- Terrain/resource atlas is imported as a default texture with mipmaps enabled.
- Unit/building, UI, and VFX atlases are imported as sprites with mipmaps disabled.
- For individual sprites, open each atlas in Unity's Sprite Editor and slice by grid using the dimensions above.
- Keep the original atlas files intact; create sliced sprites or materials as derived Unity assets.

## Prompts Used

Terrain/resources: 4x4 texture atlas, hand-painted low-poly medieval RTS materials, grass, trampled grass, dirt path, muddy dirt, stone road, cliff rock, dark soil, farm rows, wood pile, bark, leafy canopy, gold ore, gray rock, thatch, red clay roof, wooden planks.

Units/buildings: 4x4 orthographic low-poly asset atlas with blue/red workers, swordsmen, archers, captains, Town Halls, houses, barracks, towers, lumber camp prop, and gold mine prop.

UI icons: 6x4 RTS command/resource icon atlas with wood, gold, population, units, buildings, build, repair, move, attack, gather, cancel, pause, restart, victory, defeat, health, production, rally, and enemy warning icons.

VFX/decals: 5x4 battle effects atlas with projectile streaks, slash arcs, sparks, dust, construction, repair, healing, damage, pickup glints, tower bolts, smoke, rubble, rally, selection, alert, victory, defeat, and depletion markers.

V2 style pass: all replacement atlases were generated as cozy pixel-fantasy farming-RPG-inspired assets blended with dark fantasy, avoiding direct imitation of any specific game. The goal is warmer handcrafted sprites, darker gothic shadows, lantern highlights, mossy greens, dusky purples, and more magical cursed-resource details.
