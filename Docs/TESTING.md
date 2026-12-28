# Testing Checklists

## Gameplay changes
1. Open the scene relevant to the change:
   - `SampleScene` for the basic room and general movement/combat.
   - `TrapsSleep` for traps, sleeping enemies, arrows, and door behavior.
   - `LevelTest` for the procedural room-and-corridor floor.
2. Enter Play mode.
3. Confirm the room and player appear.
4. Test the relevant keyboard controls.
5. Check collision and behavior at room boundaries.
6. Check the Unity Console for errors.

For code changes, also confirm that Unity finishes compiling without errors before entering Play mode.

## Procedural-generation changes

Check that touching rooms connect through a single door, corridors have doors at room entrances rather than repeated doors along their length, and enemies and fog respect walls between adjacent floor cells.
1. Test multiple seeds.
2. Once entrance and exit systems exist, confirm they are connected.
3. Confirm the player has a safe starting area.
4. Confirm the layout is playable in real time.

## Regions, shops and classes
1. Start one new game per class; check J, the starting kit and the headgear.
2. Use DungeonRanger > Debug to visit floors 5, 6, 10, 11, 15, 16, 20, 21, 25 and 26.
3. Boss floors: the intro plays once the boss is visible, the stairs down are sealed until it dies.
4. Shop floors: buy with Space, sell through the merchant, then save, continue and confirm sold wares stay sold.
5. After floor 10, choose a mastery with O.
6. Quests: find the ghost (floors 2-4), wandmaker (7-9) and blacksmith (12-14), finish each, save and continue halfway.

## Submission
- Opening and closing UI work.
- High score and settings persist.
- At least three playable levels or scenes.
- Health or score persists between levels.
- Windows build verified.
- Source archive and demonstration video verified.

## Definition of done
Works in Play mode, no console errors, logged in `TODO.md` or the relevant design doc, and compatible with the project direction.
