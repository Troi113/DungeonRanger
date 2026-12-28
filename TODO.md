# DungeonRanger TODO

## Project status

The current project contains two runtime-generated prototypes: `TrapsSleep` is a 32×32 room with four doorways, while `LevelTest` is a seeded 32×32 room-and-corridor floor. Both include a player capsule, sleeping enemies, WASD movement, straight bow projectiles, a facing-direction melee slash, and a health HUD. `LevelTest` also contains functional one-use traps, player health, inventory data, status effects, hunger logic, pickups, and a locked chest. Sleeping enemies wake one at a time and patrol the generated floor.

The goal is to make the game playable first, then improve visuals, content, balance, and presentation.

## Current controls

- [x] `WASD` moves the player.
- [x] Movement updates the player's facing direction.
- [x] `Shift` tumbles/dashes in the player's facing direction with collision handling and a cooldown.
- [x] `J` fires a straight bow projectile.
- [x] `K` punches unarmed or attacks with an equipped melee weapon in the facing direction.
- [x] Melee hits a full tile in front of the player (two tiles for the slowest weapon, the spear).
- [ ] Playtest the tile-sized melee area; it may hit enemies diagonally close to the player's side.
- [x] Melee attack has a simple temporary slash animation.
- [x] Basic enemy targets can receive damage and be destroyed.
- [ ] Decide the exact `L` inventory or quick-slot behavior.
- [x] Add an on-screen health and hunger HUD.
- [x] Add an on-screen `I` inventory toggle.
- [x] Add an on-screen control hint for inventory.
- [x] Pause gameplay while the inventory is open.
- [x] Add an Escape pause menu with Continue and Quit to Main Menu.

## Immediate prototype stabilization

- [ ] Manually test `J` in each facing direction.
- [ ] Manually test `K` against an enemy directly in front of the player.
- [ ] Test that `K` does not damage enemies behind or beside the player.
- [ ] Test that projectiles collide with enemies and disappear correctly.
- [x] Test that projectiles disappear on walls and closed doors and pass through open doors.
- [ ] Test room-boundary collision from every direction.
- [ ] Add simple hit feedback to enemies.
- [x] Add an enemy health bar that appears after damage and respects fog of war.
- [x] Add hit feedback: hit-stop, camera shake, sparks, enemy white flash and squash.
- [x] Add two sleeping enemies that wake when hit.
- [x] Add a simple player health value with a 20-health prototype default.
- [x] Add player death and restart behavior.
- [x] Add a visible player death/game-over state.
- [ ] Replace runtime-only prototype setup with an intentional prototype scene or prefab structure.
- [ ] Remove temporary prototype shortcuts that cause unnecessary per-frame searches.
- [ ] Add a basic debug label showing player position and facing direction.

## Project organization

- [x] Create `AGENTS.md` with project rules.
- [x] Create `TODO.md`.
- [x] Create `Docs/DESIGN.md` with the approved game direction.
- [x] Create `Docs/STATE.md` with the current project state.
- [x] Create `Docs/TESTING.md` with verification checklists.
- [ ] Keep the files in `Docs/` synchronized with each milestone.
- [ ] Update `README.md` with setup, controls, and how to run the project.
- [ ] Add a Unity-appropriate `.gitignore` if version control is configured.
- [ ] Configure Git LFS for large binary assets if needed.
- [ ] Confirm that generated folders such as `Library`, `Temp`, `Logs`, and `UserSettings` are not submitted as source files.

## Playable game foundation

### Player and ranger

- [ ] Create a proper ranger player prefab.
- [x] Separate player movement, facing, health, combat, and inventory responsibilities.
- [x] Add player health and maximum health.
- [ ] Add damage, invulnerability frames, and death state.
- [ ] Add bow cooldown and attack feedback.
- [ ] Add ammunition or decide that arrows are unlimited.
- [ ] Add melee damage, range, cooldown, and hit feedback.
- [ ] Decide whether the ranger can move while attacking.
- [ ] Decide whether bow attacks require line of sight.
- [ ] Decide whether bow attacks use mouse aim, facing aim, or a future targeting mode.
- [ ] Add a ranger-specific upgrade path.
- [x] Four classes with two masteries each (Hunter, Warrior, Mage, Rogue).

### Enemies

- [ ] Create an enemy base component with health, damage, movement speed, and reward data.
- [ ] Add enemy idle behavior.
- [x] Add randomized delayed wake-up behavior for LevelTest enemies.
- [x] Immediately wake sleeping enemies when they see the player within their attention range or are hit.
- [x] Add walkable-cell patrol behavior for awake LevelTest enemies.
- [x] Add an eight-cell player detection range for LevelTest enemies.
- [x] Add circular 9-cell fog-of-war visibility around the player.
- [x] Keep walls and door frames visible as the map outline.
- [x] Block visibility through closed doors and reveal the area beyond opened doors.
- [x] Track separate visible, visited, mapped, and invisible fog states.
- [x] Add enemy wandering behavior.
- [ ] Add enemy detection radius and line-of-sight checks.
- [x] Add enemy chase behavior.
- [x] Add a close-range enemy attack with a cooldown.
- [ ] Add enemy attack windup and cooldown.
- [ ] Add enemy hit reactions.
- [ ] Add enemy death feedback and cleanup.
- [x] Add rat and albino rat mobs for floors 1–4, plus Goo damage range, defense, and ooze.
- [ ] Show active status effects (bleeding, ooze, poison) on the HUD.
- [ ] Playtest and balance rat/albino/Goo health, damage, defense, and the 1/30 albino chance.
- [ ] Consider Pixel Dungeon-style hit/miss accuracy once there is hit feedback to show misses.
- [ ] TrapsSleep and LevelTest still spawn the old generic enemy (via `PrototypeBootstrap`).
- [ ] Add a simple ranged enemy.
- [ ] Add at least one enemy that creates a positioning challenge for the ranger.
- [ ] Add enemy experience or score rewards.
- [ ] Add encounter limits so the player is not attacked by the entire level at once.

### Combat and live-play rules

- [x] Establish a shared prototype damage and health system.
- [ ] Add combat cooldowns that feel good in real time.
- [ ] Extend projectile collision to additional terrain and objects as they are added.
- [x] Add swept arrow collision against enemies and walls, and slow normal enemies on bow and melee hits.
- [ ] Add clear attack telegraphs for enemies.
- [ ] Add damage numbers or another readable hit indicator.
- [ ] Add a temporary invulnerability window after player damage.
- [ ] Add simple knockback or stagger only if it improves combat.
- [ ] Add optional auto-targeting later only if straight shooting feels insufficient.
- [ ] Ensure attacks do not create excessive allocations or searches during play.

## Procedural dungeon generation

### Generator foundation

- [x] Define a logical grid representation for the dungeon.
- [ ] Define terrain data for floor, wall, door, water, grass, trap, entrance, and exit.
- [ ] Implement recursive room splitting or a comparable constrained room generator.
- [x] Generate a seeded set of non-overlapping rectangular rooms.
- [x] Connect rooms with corridors.
- [x] Place doors at carved room entrances and wall off the remaining room boundaries.
- [x] Support adjacent rooms connected by one door and corridor connections with doors at room entrances.
- [x] Connect all generated rooms and add an alternate route for a loop.
- [x] Route corridors around unrelated rooms instead of cutting through them.
- [x] Retry unsuitable room placements before constructing the floor.
- [x] Add a deterministic seed for the first level test.
- [ ] Add a way to display or log the active seed during testing.
- [ ] Add a post-generation validation pass.
- [ ] Reject or regenerate layouts that are impossible or unfair.

### LevelTest milestone

- [x] Create `Assets/Scenes/LevelTest.unity`.
- [x] Generate a playable 32×32 room-and-corridor floor at runtime.
- [x] Build walls around carved floor cells.
- [x] Add visible doors at room/corridor connections.
- [x] Add opening door panels with room-scoped enemy alert behavior.
- [x] Spawn the player in the first generated room.
- [x] Spawn sleeping enemies in later generated rooms.
- [x] Configure `LevelTest` as dungeon level 4 with a source-inspired 6–8 starting mob range.
- [x] Place the eight visible prototype trap markers in generated floor cells.
- [x] Enlarge LevelTest terrain tiles to four world units while keeping trap markers one world block wide.
- [x] Add generated entrance/exit positions and an exit marker.
- [ ] Add layout validation and unreachable-room detection.
- [x] Check connectivity, unique doors, and alternate routes across 120 seeds.
- [ ] Playtest movement, door transitions, and combat across different layouts and tune dimensions.

### Live-play generation rules

- [ ] Use rooms large enough for bow combat and dodging.
- [ ] Use corridors at least two tiles wide where appropriate.
- [ ] Avoid placing enemies directly on the entrance.
- [ ] Avoid placing unavoidable traps at entrances or in one-tile passages.
- [ ] Guarantee retreat routes near combat encounters.
- [ ] Guarantee enough recovery opportunities per level.
- [ ] Keep the boss arena large enough for ranged movement.
- [ ] Add encounter zones that activate when the player enters a room.
- [ ] Add room-level enemy and loot budgets.

### Terrain and special rooms

- [x] Add eight prototype trap types with equal 1/8 generation probability.
- [x] Allow traps to start visible or hidden.
- [x] Activate traps once when the player steps on them.
- [x] Add prototype effects for damage, damage-over-time, movement blocking, and enemy wake-up.
- [ ] Add room painters for standard rooms.
- [ ] Add room painters for treasure rooms.
- [ ] Add room painters for trap rooms.
- [ ] Add room painters for healing or recovery rooms.
- [x] Shop rooms on floors 6, 11, 16 and 21.
- [ ] Add water patches.
- [ ] Add grass or concealment patches.
- [ ] Add decorations after the gameplay layout works.
- [ ] Improve functional visible and secret traps with fair telegraphing.
- [x] Add Pixel Dungeon blobs: spreading toxic and paralytic gas, fire; traps and Liquid Flame use them.
- [x] Rebuild status effects as Pixel Dungeon buffs (Burning, Bleeding, Poison, Cripple, Slow, Paralysis, Invisibility) with a HUD buff indicator; hunger is a Hungry/Starving debuff.
- [ ] Playtest buff damage in real time (Burning is deadly at 1–4 per second); save active buffs with the run.
- [ ] Playtest gas damage and paralysis in real time; consider saving blobs and adding flammable terrain.
- [ ] Add line-of-sight and visibility data for walls and obstacles.

## Level progression

- [x] Add a separate DungeonGameplay scene with four generated floors and a generated Goo arena.
- [x] Add up/down stair visuals and a Space interaction to descend.
- [x] Allow up stairs to return to previously visited floors while preserving their runtime state.
- [x] Keep player health and inventory while replacing generated floors in the same scene.
- [x] Make Goo drop the Amulet of Glory; picking it up opens a congratulations scene.
- [ ] Playtest all four stair transitions and the Goo victory and restart flows.
- [x] Add Goo's telegraphed, straight-line charge attack.
- [ ] Playtest and balance Goo's charge attack during a full run.
- [x] Lengthen and speed up Goo's charge (18 units at 4.5x speed) and knock the ranger back on hit.
- [ ] Playtest Goo's knockback distance and the longer charge.
- [x] Give Goo an original slime look with silly hit faces, triple its size, and add a slowing slime trail that blocks tumbling.
- [x] Boss fixes: no squish/falling out of the world, 7–11 damage charge, caustic glob ranged attack, Goo squeezes through corridors.
- [x] Reduce floor-5 water to scattered pools (~15%).
- [x] Goo death animation: swell and burst into bouncing goo bits.
- [x] Ranger death sequence: slow motion, red flash, camera push-in, death clip, delayed game-over fade.
- [ ] Playtest giant Goo: hit faces, slime trail slowdown/no-tumble, charge and knockback at the new size (look and arena fit checked).
- [x] Scale traps to four times their width (full tile).
- [ ] With full-tile traps, avoid trapping one-cell corridors and doorways so traps stay avoidable.
- [x] Show armed traps bright and glowing, spent traps dark.
- [x] Use the low-poly trap model (rebuilt in code) with runes in each trap type's color.
- [x] Hold Space with nothing to interact with to search and reveal hidden traps within 6 tiles.
- [x] Base search on Pixel Dungeon: stand still to search, visible cells only, plus 10% passive noticing of adjacent hidden traps when entering a cell.
- [ ] Playtest search hold time, 6-tile range, and passive awareness; consider a Ring of Detection or awareness growth later.
- [ ] Check the armed-trap glow in a standalone build (URP may strip the emission variant for runtime-made materials; the bright vs dark color still shows).
- [ ] Create a four-level procedural progression.
- [x] Create a fifth boss level (Pixel Dungeon SewerBossLevel style: sewer layout, water patches, Goo's room, sealed stairs).
- [ ] Playtest floor 5: Goo room size for the 3x Goo, water healing rate, seal/unseal; save/restore does not keep the seal.
- [ ] Decide whether the first four levels share a sewer theme or use different themes.
- [ ] Level 1: tutorial layout and basic enemies.
- [ ] Level 2: denser encounters and more environmental variation.
- [ ] Level 3: tougher enemies and stronger hazards.
- [ ] Level 4: elite encounters and reduced recovery.
- [ ] Level 5: boss approach and boss arena.
- [ ] Add level entrances and exits.
- [ ] Add scene or level transition logic.
- [ ] Persist player health between levels.
- [ ] Persist score or progression between levels.
- [ ] Keep a separate boss arena layout or strongly constrain its generation.
- [ ] Implement one original boss with readable attack patterns.
- [ ] Add boss health, phases, and defeat state.
- [x] Add victory progression after the boss is defeated and its amulet is collected.

## Inventory and items

- [x] Define a 20-slot inventory model.
- [x] Reserve weapon, armor, and two artifact/ring equipment slots.
- [x] Add a prototype status-effect component for buffs/debuffs foundation.
- [x] Add prototype hunger states: satiated, hungry, and famished.
- [x] Damage the player over time while famished.
- [x] Regenerate 1 health every 5 seconds while Satiated.
- [ ] Playtest regeneration rate against enemy damage.
- [x] Add a 4-column by 5-row inventory overlay opened with `I`.
- [x] Add WASD/arrow navigation, `J` item actions, and `Esc` to deselect.
- [x] Start with a permanent bow in a general inventory slot; shooting does not require equipping it.
- [x] Generate melee weapon pickups and allow equipping, swapping, and unequipping them.
- [ ] Playtest and balance melee weapon damage, reach, and cooldown across the generated floors.
- [x] Add cloth, leather, and mail armor pickups (one per floor) that absorb a random 0–(tier + upgrades) damage per enemy hit.
- [x] Give unidentified weapons and armor a chance (default 15%) to become cursed when equipped.
- [ ] Playtest and balance armor absorption against enemy and Goo damage; enemies deal 1, so armor blocks many hits outright.
- [ ] Decide whether heavier armor needs a drawback (Pixel Dungeon uses Strength requirements; DungeonRanger has no Strength yet).
- [ ] Artifacts are removed for now (slots are one wand, one ring); revisit if artifacts come back.
- [x] Add Space-bar item pickup interaction.
- [x] Add a key pickup and locked chest interaction.
- [x] Add generated prototype items to LevelTest.
- [x] Add stackable Challenge, Upgrade, Remove Curse, Teleportation, Identify, and Magic Mapping scrolls.
- [x] Add per-run unidentified rune labels, item selection, curse removal, and melee weapon upgrades.
- [ ] Add a real-time scroll-reading animation or delay if desired; scroll effects currently apply from the paused inventory.
- [x] Extend Upgrade scrolls to armor.
- [ ] Extend upgrade and identification effects to rings and wands when those systems exist.
- [x] Make health potions usable from the inventory.
- [ ] Make equipment slots affect combat or player stats.
- [x] Generate floor items like Pixel Dungeon (food, Strength/Upgrade quotas, weighted random categories with halving).
- [x] Add Strength as a stat and Potion of Strength; weapons and armor have Strength requirements.
- [ ] Playtest item counts per floor, Strength requirements, and encumbrance penalties.
- [x] Add Pixel Dungeon potions: Healing, Strength, Experience, Invisibility, Liquid Flame (random colors, identify, drink/throw, confirmations).
- [x] Add hero experience and levels (needed for Experience and future talents).
- [x] Add Huntress tier-1 talents (adapted Nature's Bounty, Survivalist's Intuition, Followup Strike, Nature's Aid) with a T talent screen.
- [ ] Playtest talents and the leveling pace (rats give 1 XP; reaching level 5 may need more XP sources).
- [ ] Playtest potion effects, fire damage, invisibility, and leveling pace.
- [ ] Add item stack counts and duplicate-item behavior.
- [x] Add Drop and Throw inventory actions; thrown items open doors, trigger traps, and land before walls.
- [x] Detect traps for thrown items by grid cell instead of physics; make traps one flat plate with a taller trigger.
- [ ] Playtest Drop and Throw: walls, closed doors (held open), hidden traps, stacks, equipped items.
- [ ] Decide whether thrown items should hit enemies and whether item-triggered gas/fire traps need an area effect.
- [ ] Define the `L` key behavior.
- [x] Add weapon slot and armor slot placeholders.
- [ ] Add bow and arrow data.
- [x] Add a prototype healing item.
- [ ] Add one utility item.
- [ ] Add one ranger-specific item or ability.
- [x] Add item pickup behavior.
- [ ] Add item persistence between scenes.
- [ ] Keep the first item system small; add Pixel Dungeon-style complexity later.
- [ ] Decide whether unidentified items are part of the final game.

## User interface and assignment requirements

### Opening and closing UI

- [x] Create a title screen.
- [x] Add a start game button.
- [x] Add a settings panel (volume, fullscreen) saved in PlayerPrefs.
- [x] Add a quit or close-game option appropriate for the target platform.
- [x] Create a game-over screen with score, Retry, and Main Menu.
- [x] Create a prototype victory screen with a return-to-menu option.
- [ ] Add restart and return-to-title actions.

### In-game UI

- [x] Add player health display.
- [x] Add score display.
- [x] Add timer and floor display.
- [ ] Add enemy count or encounter status.
- [ ] Add bow cooldown or ammunition display if needed.
- [x] Add inventory/quick-slot display.
- [ ] Add readable controls and feedback.

### Persistence

- [x] Add a Games in Progress screen with New Game, Continue (floor and last played), and Back.
- [x] Save the run on quit and restore it on Continue; delete it on death or victory.
- [ ] Playtest save/continue across several floors, after dropping/throwing items, and after Goo dies.
- [ ] Save status effects and door states if needed.
- [x] Fill in the Leaderboards screen.
- [ ] Playtest score values, game-over screen buttons, and leaderboard after a death and a win.
- [x] Restore the pixel-art UI and style Games in Progress, the new-game confirmation, Leaderboards, and the Drop/Throw actions.
- [ ] Playtest the styled inventory, item-action popup (with Drop/Throw), pause menu, and death screen.
- [ ] Check the UI colors in a standalone build (the Linear color-space correction was verified only in the editor).
- [x] Add persistent high score (top 10 leaderboard).
- [x] Add persistent user settings.
- [ ] Add persistent audio and control settings if used.
- [ ] Add player health persistence between scenes.
- [ ] Add score persistence between scenes.
- [ ] Test persistence after closing and reopening the game.
- [ ] Use a clear save format and keep save logic separate from gameplay logic.

## Visuals, audio, and feel

- [ ] Play-test the latest touch-ups (compile-checked only): rat four-legged gait and bite, darker lighting and lantern vs fog, door model, door burning and the doorway burn hold, 3D-rendered inventory icons (transparent background and colors in URP), the arm/weapon stretch at the strike.
- [ ] Play-test the feel touch-ups (compile-checked only): hero size/speed, the 12 attack moves (bone poses, left-hand jab and two-handed grips), rat bite, faster enemies and Goo charge, 2x drops and their yellow lights (they can light up fogged cells), trap reveal dust and fade, point-blank arrow misses, the E x5 Log (check it captures notices, traps, scroll/potion results, weapon identify after 20 hits, scroll burning), lighter burn damage, the toned-down K warp, the 1.5x hero (camera framing, doorways, collider fit). Bow shot animations (bone directions, chest twist sign, bow limb bend and string, bow size vs the 1.5x hero).
- [ ] Play-test the visual pass (seen only in a few editor frames: floor seams gone, water visible): status particle effects and HUD buff icons, floating -N/+N numbers, armor/scroll models and their icons, the KayKit chest size/facing and lid hinge direction (unverified), gradual healing potion, throw no longer firing an arrow, water douse of Burning, water amount on floors 1-4.
- [ ] Play-test (compile-checked only): keys tally HUD and per-floor keys, treasure rooms (unlocking while standing in the doorway opens the door, choice, one entrance only, made dead ends (walled-off doors look right, the floor stays connected), padlocks, silver key unlock, gold chest + wand, keys placement, save/load), no items on floor 5, faster leveling, all four wands (equipping in the wand slot, old saves sorted into wand/ring slots, Scroll of Upgrade, aim, charges, recharge, each effect and look; sheep blocking), the Spirit Bow growth, rings (each effect incl. Strength, curses binding, gem colours per run, kind unknown until 60 s worn, upgrades, one wand + one ring per run from gold chests), the Showcase wands and rings rooms. L is used for wands although AGENTS.md says L is reserved; update AGENTS.md if that rule is retired. In-progress saves: item placement on floors 1-4 can differ from before (treasure rooms and rings change generation).
- [ ] Play-test (compile-checked only): 1.5x hero (camera framing, walls now shorter than the hero), the inventory lighting fix, soft water edges and lilies, moss/algae/wall slime/fireflies/beetles (look, performance, firefly lights), hidden doors (look, search/notice reveal, enemies stop at them, thrown items and arrows, save/load), the sleep rework (wake distance, door alerts, wandering share), Goo hunting from the start.
- [ ] Play-test (compile-checked only, sounds never heard): the eight themed trap sounds (loudness matched to the music by RMS; check by ear), gas/electricity loops fading with their blobs, the trap squeeze-and-puff, alarm wave rings, the electricity blob (damage, water spread, sparks), summoned rats near the trap (reveal dust, fade-in, fog hiding, save/load), trap screen effects, the new sheep (look, blocks corridors, the ranger never gets stuck in one), the closer camera. Lingering gas and fire damage after the trap do not replay the screen effect.
- [ ] Play-test (compile-checked; shader not yet compiled by Unity): hidden-door fog mask. From the room, the corridor behind an undiscovered hidden door should be pitch black, the secret wall should look like any other wall, and the mask should clear once the door is found.
- [ ] Play-test (compile-checked only): the blue energy arrow (glow strength, trail, light cost with many arrows), enemies opening and closing doors (rats, Goo, a door closing on an enemy, dead enemies in a doorway), the Showcase scene after reopening Unity. Editor noise: an Inspector exception if a generated showcase object is selected while scripts recompile.
- [ ] Play-test (compile-checked only, nothing seen in Unity yet): the darker mood (lighting, lantern flicker, the fainter floor mist and dust motes, readability), old blood and wall scratches (wall offset, alpha-clip thin lines at distance), skeleton remains (0.6 size next to the 1.5x hero, trap sound volume at half the music, half-strength trap screen effects, poses, placement off items/traps), red threat glow (strength, water cells, Goo's big glow), Goo's see-through body and yellow eyes (the eye light is not hidden by the fog), gnolls (model size/facing, walk, spear jab, bestiary mix), the mimic (chest look, spring, reveal sound and sparkles, hop and chomp, lid fangs following the lid, loot drop, save/load before and after springing). In-progress saves: floors 2-4 now roll gnolls, so restored enemies can change type.
- [ ] Play-test (compile-checked only): alarm traps drawing every monster on the floor to the trap, the level-up text, shine and stars, the smaller gnolls, the tougher Goo (35 health, armor 2, contact 3, charge 9-13) and gnolls (8 health, 1-4), the 3x slower Spirit Bow growth.
- [ ] Play-test (compile-checked only): sewer crabs on floors 3-4 (the giant crab model: which way its front faces (`ModelYaw` in PrototypeCrabModel), size, orange tint over the grey texture, clip names after import, sideways walk direction, attack and death clips, the root hold, scuttle and claw snaps, 2x speed through doors and corridors, relentless chasing, balance against the ranger).
- [ ] Play-test (compile-checked only): bow 0.8 s and wand 3 s cooldowns with the reload bars under the hero, crabs sleeping and waking like other mobs, the new summoning sound (by ear, synced with the reveal), gnolls at 80% size, the fainter mist, monsters wandering around the body after game over (and the game-over screen still working).
- [ ] Mimic and gnoll: PD's gold drop / gold steal are skipped until the game has gold. Swarms, skeletons and thieves from PD's sewer bestiary are not in yet; the crab's mystery meat drop is skipped.
- [ ] Play-test (compile-checked only): Goo's slime puddles hidden outside your view, Goo contact damage 2 every second while close.
- [ ] Play-test (compile-checked only): the PD-style fog overlay (soft corner edges, 80% dim explored and mapped areas, walls and doors at room edges not darkened, closed doors letting about half of the next cell show faintly, the stairs beam over the fog, no flipped or offset fog on Mac and Windows, Mobile_RPAsset has the depth texture off but the camera requests it).
- [ ] Play-test (compile-checked only): the three-slot Games in Progress panel (continue, delete confirm, New Game in an empty slot), trap reveal when stepped on, the new fog (room-wide view, 3-cell corridor sight, black covers not hiding visible things at room edges, camera framing with the black background), the hidden stairs beacon, and the menu clap volume/feel.
- [ ] Play-test (compile-checked only): damage shake strength and the pause-menu toggle, the minimap (fit, colors, markers) and the bottom-left floor panel not overlapping prompts, chests now facing the camera with the lid opening backward.

- [ ] Play-test the item models (compile- and import-checked only): their colors, sizes on the floor, the potion liquid tint and see-through glass, and how each weapon sits in the hand (grip offsets in `PrototypeItemVisuals.HeldSize`). Old saves holding a knuckleduster or sickle lose that item.
- [ ] Play-test the touch-ups (compile-checked only): thrown item models and tumble, stairs fitting their cell against the wall, the stairs light beam seen from other rooms and its brightness near the camera, the boss floor's extra water (0.42 fill), talents on O.
- [ ] Play-test (compile-checked only): combat/interaction sounds (loudness vs music and traps, whether the gibberish incantations read as speech, door creaks from enemies nearby, enemy attack sounds per mob), crab evasion (35% feels right, sideways skitter), crabs 20% smaller, summoned creatures leaping out of the trap (arc on each model incl. the animated crab, landing squash), trap shout-out text, the Battle Text setting in both menus (button layout in the taller pause panel and settings panel). Sounds are not positional; a gripping trap set off by a thrown item still shouts "GRIPPED!".
- [ ] Play-test (compile-checked only): the new door opening sound, bow cooldown 0.44 s, Scroll of Challenge drawing the floor to the reading spot, death animations (topple direction, pivot staying above the floor for rats/gnolls/mimics, sink), potion shatter sound and shards, wand Firebolt/Poison hitting every creature in the landing cell. Thrown potions already broke and were removed from the inventory in code; if one still stays in the inventory or lands as a pickup in play, that is a bug to chase with steps to reproduce.

- [ ] Choose the final camera style.
- [ ] Choose the final pixel-art or stylized 3D presentation.
- [ ] Create a consistent palette.
- [x] Replace the player capsule with the KayKit Ranger (idle/run/death animations).
- [x] Dress floors and walls with KayKit Dungeon Pack pieces in a sewer style.
- [ ] Replace doors, stairs, chests, items, and traps with KayKit pieces (see Docs/KAYKIT_HANDOFF.md).
- [ ] Playtest Ranger running/death animations and facing; check torch-light performance.
- [ ] Replace primitive enemies with original enemy assets.
- [x] Use Rat Pack models for Rat (brown) and Albino Rat (white).
- [ ] Confirm the Rat Pack's author and license and record them in Docs/CREDITS.md.
- [x] Add a code-driven walk motion (bob and rock) for the rat models.
- [ ] Playtest rat model size, facing, walk motion, and visibility in fog.
- [ ] Create dungeon floor and wall assets.
- [ ] Create bow, arrow, and melee visual assets.
- [x] Replace the box swing with code-driven punch, slash, and stab animations and weapon models in hand.
- [ ] Playtest attack poses and feel (wind-up length, hit-stop, shake strength, trail placement) and tune.
- [ ] Add projectile trail or impact effect.
- [ ] Add enemy death effects.
- [ ] Add player damage feedback.
- [x] Add music: menu, dungeon, Goo battle, and victory tracks (generated, replaceable).
- [ ] Listen to the generated tracks and replace any you dislike.
- [ ] Add bow, melee, hit, pickup, and UI sounds.
- [ ] Add lighting and atmosphere after the level layouts are stable.
- [ ] Record asset sources and credits in the project documentation.

## Balance and testing

- [ ] Create a repeatable test checklist.
- [ ] Test at least ten procedural seeds.
- [ ] Test that every seed has a reachable exit.
- [ ] Test that the player cannot leave the room or level boundaries incorrectly.
- [ ] Test bow combat at short, medium, and long range.
- [ ] Test melee combat against multiple enemies.
- [ ] Test enemy difficulty progression.
- [ ] Test health and score persistence.
- [ ] Test title, game-over, victory, and restart flows.
- [ ] Test settings persistence.
- [ ] Test the game with a fresh save.
- [ ] Test the game after closing and reopening Unity.
- [ ] Test performance on the M2 MacBook Air.
- [ ] Test a Windows build on an available Windows machine or environment.

## Submission requirements

- [ ] Confirm the final game satisfies the opening and closing UI requirement.
- [ ] Confirm persistent high score and user settings.
- [ ] Confirm challenging but achievable gameplay.
- [ ] Confirm in-game time, score, or enemy UI.
- [ ] Confirm at least three levels or scenes.
- [ ] Confirm health or score persists between scenes.
- [ ] Confirm original look and feel.
- [ ] Confirm meaningful programming complexity.
- [ ] Create a clean source-project zip.
- [ ] Create a complete Windows build.
- [ ] Zip the Windows build folder.
- [ ] Record the demonstration video.
- [ ] In the video, demonstrate each grading requirement.
- [ ] Upload the source zip, Windows build zip, and video to Canvas or approved cloud storage.
- [ ] Verify that all submission links work before the deadline.

## Deferred or intentionally out of scope for now

- [ ] Auto-targeting bow attacks.
- [ ] Multiple hero classes.
- [ ] The original 26-floor progression.
- [ ] Multiple bosses.
- [ ] Large NPC quest systems.
- [ ] Full Pixel Dungeon item-identification complexity.
- [ ] Extensive procedural environmental effects.
- [ ] Final art polish before the playable loop is complete.

## UI / Goo presentation follow-ups

- Play-test the Goo fight on Floor 5: boss health bar, slime puddles, caustic glob trail/splat, charge telegraph and spray (only compile- and Showcase-checked).
- The slime trail and glob still create/destroy GameObjects per puddle/bubble/splat (prototype shortcut; pool them if Goo gets heavier).
- Rebuild WebGL / Windows / Mac submission builds so they include the new UI, font, logo and app icon.

## Gameplay tweak follow-ups

- Play-test: lightning trap next to water, K-hit enemies chasing, mimic tell after a search, turning while gripped, poison wand cloud, boss bar/music on entering Goo's room.
- Mimic "suspected" state is not saved (a reload hides the tell until you search again).
- Root cause of "enemies stop attacking after a K hit" was not pinned down; the 10 s hunt timer works around it.
- Boss intro: Goo's cute face reads small under the pink wash from the high camera; a lower angle hits the sewer waterline. Tune `cuteDistance` / camera height if it should be closer.


## 26-floor expansion follow-ups

- [ ] Play a full run by hand with each class. Balance (enemy health and damage, gold, prices, mastery strength, score) is a first guess and untested.
- [ ] Check keyboard selling, the mastery keys and walking over gold by hand (the automated run called these directly or skipped them).
- [ ] The Warrior's ground slam (`PrototypeGroundSlamAttack`) searches the scene for enemies on each use (`FindObjectsByType`); use the run's enemy list instead.
- [ ] Builds: materials made in code may lose shader variants, so new effects can look worse in a build than in the editor. The Submission builds predate this expansion.
- [ ] All classes share the Ranger model with different headgear.

## Bestiary and quest follow-ups

- [ ] Play the new enemies, bosses and quests by hand: balance, readability of the effects and dialogue keys (only an automated run so far).
- [ ] Left out from Pixel Dungeon: the blacksmith's pickaxe as a weapon and the shopkeeper fleeing when attacked.
- [ ] Region bosses look up their renderers and minions with `GetComponentsInChildren`; cache them if a profile shows it.

## Music follow-ups

- [ ] Listen to every region and boss song in play (checked by measurement and an automated run only): the mix, the synthesized voices, loudness against the effects, and the battle trigger (`PrototypeCombatIntensity`).
- [ ] `dungeon.wav` and `boss_goo.wav` are no longer played but still ship in builds (they are in Resources; `Tools/Music` reads `boss_goo.wav` to cut the loop). Move them out of Resources if they are not wanted back.
- [ ] Check the size and memory of the WebGL build with the 12 new songs.

## Class hierarchy follow-ups

- [ ] Rings are still a data table (`PrototypeRings`), and trap sounds and screen effects still look up by trap type; move them into subclasses if they gain behaviour.
- [ ] Attacks, wands, gas/fire blobs, alarm and summoning traps and the Challenge scroll also find enemies with `FindObjectsByType` when used; share the run's enemy list.
- [ ] Water looks the same (green, lily pads) in every region; give each region its own water colour if wanted.
