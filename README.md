# Low-Poly Medieval RTS

This is a Unity desktop RTS prototype. Open this folder with Unity Hub using a current Unity LTS version, then press Play. The skirmish scene is generated at runtime from code, so the project does not depend on authored prefabs or imported assets.

## Controls

- `WASD` or mouse at screen edge: pan camera
- Mouse wheel: zoom
- Left click: select
- Left drag: box-select units
- Right click ground: move selected units
- Right click tree/gold: workers gather
- Right click enemy: attack
- `Esc`: pause or cancel building placement

## Gameplay

- Gather wood from trees and gold from rocks.
- Use the command panel to train workers, swordsmen, and archers.
- Select a worker to place Houses, Barracks, and Towers.
- Destroy the enemy Town Hall to win. Lose your Town Hall and the match ends.

## Notes

- The game uses primitive low-poly placeholders generated in C#.
- Movement is simple RTS steering rather than baked NavMesh, so the map works immediately without editor baking.
- Multiplayer, fog of war, campaign missions, save/load, and advanced pathfinding are intentionally out of scope for this first version.
