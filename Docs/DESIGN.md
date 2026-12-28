# Design Direction

## Reference
Use the original Watabou Pixel Dungeon source as an architectural and gameplay reference, not as code to translate line by line. Implement with C#, Unity scenes, GameObjects, prefabs, ScriptableObjects where useful, and the Input System.

## Planned game
- Real-time WASD movement and combat.
- Four hero classes (Hunter, Warrior, Mage, Rogue), each with two masteries unlocked by the floor 10 boss.
- 26 floors in five regions of five (Sewers, Prison, Caves, Sunken City, Ember Halls); every fifth floor is a boss, floor 26 holds the Amulet.
- Gold, and a merchant on the first floor of each region after the sewers (6, 11, 16, 21).
- Enemies, bosses (Goo, Tengu, DM-300, King of Dwarves, Yog-Dzewa) and quest givers (sad ghost, wandmaker, blacksmith) after Pixel Dungeon.
- Procedural room-and-corridor dungeon inspired by Pixel Dungeon.
- Separate boss arena or strongly constrained boss layout.
- Original game identity, visuals and texts.

## Priorities
1. Playability first, with primitive visuals and simple systems.
2. Polish, generated art, audio, and extra content only after the core loop works.

## Licensing
Respect the original Pixel Dungeon license and attribution requirements if any source, asset, or design is reused. Prefer new Unity code and original assets.

## How to win
1. Choose a hero class.
2. Descend through the dungeon.
3. Explore each floor for equipment, potions, scrolls, food, and keys.
4. Defeat the boss of each region (floors 5, 10, 15, 20, 25) to unseal the way down.
5. Take the Amulet of Glory on floor 26, win the game!
