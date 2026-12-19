# Art style

The look of Myth Army: how every sprite is drawn, which colors it uses, and the rules the content must follow. The files live in `Packages/com.kruchaang.mytharmy/Content/Art/`; task 16.4 packs them into one atlas for the renderer.

## Purpose

One original, friendly, top-down cartoon look for the army, the ghosts, the base, the road and the effects, readable on a phone where a unit is only 16-24 px wide. Everything is original: no name, art, icon, level layout or UI look of any existing game is used.

## View and orientation

- Bodies are seen from above, with a slight tilt so faces and headgear read.
- Units walk from the school (screen bottom) to the gate (screen top), so **units face up** (north).
- Enemies walk down, so **enemies face down** (south).
- The renderer draws quads and does not rotate them, so every sprite is drawn already facing its way. Projectiles are drawn flying up.
- Bodies are drawn in screen-y order by the renderer, so a sprite must not rely on a fixed shadow offset beyond its own cell.

## Shape language

Round, chunky and simple: circles and ellipses for bodies, heads, shields and drums; one long thin shape for a weapon. No tiny details that vanish at 24 px; small details (eyes, bands, studs) are only a pixel or two and may disappear without losing the read.

## Outline

A bold dark outline on every shape: **3 px at a 64 viewBox** (about 1 px at 24 px). Inner details use 1.5-2.4 px. Units, world and effects use the brown outline; ghosts use a dark violet outline.

## Palette

| Role | Hex |
|---|---|
| Outline (units, world, props) | `#2b1d14` |
| Outline (enemies) | `#231a3a` |
| Army rim (warm, gold-orange) | `#ffb938` |
| Enemy rim (cool, cyan) | `#8fe3ff` |
| Enemy glow fill (violet, 20 percent) | `#a07cff` |
| Skin, hair, cloth sash | `#f4bf8f`, `#3a2a22`, `#f5e6c0` |
| Steel, wood, shield | `#dfe4ea`, `#b9824a`, `#c98b4a` |

Unit accents (one dominant clothes and headband color each; they are what tells the eight apart at 24 px):

| Tier | Unit | Accent |
|---|---|---|
| 1 | Guard | `#2f6fd0` blue |
| 2 | Archer | `#2fa24a` green |
| 3 | Twin Blades | `#8a4fc8` purple |
| 4 | Spear Thrower | `#17a2a8` teal |
| 5 | Net Caster | `#ee6fa8` pink |
| 6 | Blowgun Hunter | `#8b5a2b` brown |
| 7 | War Drummer | `#c8374f` crimson |
| 8 | Rocketeer | `#f2cf2a` yellow |

Enemies: will-o'-wisp flame `#8be9ff` with core `#e9fbff`; Krasue skin `#e8dccb`, hair `#3a2c58`, glowing ribbon `#5fe8ff`; Phi Pop skin `#6fa86a` / `#86bd7a`, hair `#2d2a3c`, eyes `#ffe65a`; Pret `#cfd6c8` / `#e3e6d6`; Yak skin `#6a5fb5` / `#7b70c8`, hair `#e07a2a`, tusks `#f5f0dc`, club `#8a5a2a`.

World: grass `#6dbb4a` (tuft `#4f9a36`, fleck `#82cc5c`); dirt road `#cfa971`, road mid `#bfa467`, road edge `#a9b85a`, pebbles `#a77f4e`, ruts `#b8905c`; thatch `#dcb85c` / `#b88a3c`; hut wood `#a87444`; bamboo `#7fb83c` / `#b5dc6a`; leaves `#4ea63c`; rock `#9aa0a8`; bush `#3f9a3c`; haystack `#d9b45a`. Effects: puff `#f2f2f5` with `#8a8a96`; wisp `#bfe9ff` with `#6aa6d0`. UI: star `#ffcf33`, pip `#4fd0e8`, icon background `#3a3a7a` to `#15122e`.

## Team rims

- **Army: warm.** A gold-orange `#ffb938` ring (3 px stroke, light fill) under every unit.
- **Enemies: cool and ghostly.** A cyan `#8fe3ff` ring over a faint violet glow under every enemy.
- The rim is what separates teams in a crowd at 16-24 px; it must stay visible on both grass and the road.

## Sizes

- Units, enemies, effects, tiles and props: 64 x 64 cells (the Yak fills more of its cell than the others).
- Projectiles: 32 x 32. Star 32, rank pip 16.
- School hut and bamboo gate: 128 x 128. Game icon: 512 x 512.
- Everything must read at 16-24 px; keep about 2 px of margin inside the viewBox.

## Melee and ranged silhouettes

- **Melee** (Guard, Twin Blades): compact and wide: a round shield out to one side, or two blades out to both sides.
- **Ranged**: one long thin shape pointing forward (up): bow arc with arrow (Archer), spear (Spear Thrower), blowgun tube (Blowgun Hunter), bamboo rocket (Rocketeer). The Net Caster holds a round net up front and the War Drummer a big round drum in front.

## Content rules

- No blood, guts, splatter, corpses or organs. A death is a small smoke puff (`puff.svg`) or a fading wisp (`wisp.svg`).
- Krasue is a floating head with long hair and a glowing cyan ribbon only; nothing hangs from the neck.
- No religious objects: no spirit houses, temple guardians, Buddha, monks' robes, crowns or temple-guardian armor. The Yak is a plain folk-tale ogre with a club.
- The army wears Thai old-soldier clothes: pha chong kraben (wrapped pants), a cloth sash, a headband or simple cloth cap, bare arms. No insignia, badges, flags or marks of any real army.
- The enemies are original drawings of Thai folk-tale ghosts (phi khamot, krasue, phi pop, pret, yak).
- The school sign is a blank board: no text in any sprite.
- Every design is original; no recognizable character or style of an existing game.

## Files

| File | Size | Shows |
|---|---|---|
| `Units/guard.svg` | 64 | sword and round shield, the tank (blue) |
| `Units/archer.svg` | 64 | bow arc and arrow (green) |
| `Units/twin_blades.svg` | 64 | two swords out to the sides (purple) |
| `Units/spear_thrower.svg` | 64 | long spear held up (teal) |
| `Units/net_caster.svg` | 64 | round fishing net held in front (pink) |
| `Units/blowgun_hunter.svg` | 64 | angled blowgun tube and quiver (brown) |
| `Units/war_drummer.svg` | 64 | big round drum with two sticks (crimson) |
| `Units/rocketeer.svg` | 64 | bamboo bang fai rocket on the shoulder (yellow) |
| `Enemies/will_o_wisp.svg` | 64 | small floating flame-light ghost |
| `Enemies/krasue.svg` | 64 | floating head, long hair, glowing ribbon |
| `Enemies/phi_pop.svg` | 64 | hunched green ghoul with wild hair |
| `Enemies/pret.svg` | 64 | very tall thin pale ghost, long arms, tiny mouth |
| `Enemies/yak.svg` | 64 | boss ogre with tusks, wild hair and club |
| `World/school_hut.svg` | 128 | stilt hut with thatch roof and a blank sign board |
| `World/bamboo_gate.svg` | 128 | bamboo-grove gate with a ghostly glow |
| `World/grass_tile.svg` | 64 | seamless grass |
| `World/road_tile.svg` | 64 | vertical dirt road, tiles top to bottom |
| `World/road_joint.svg` | 64 | round dirt patch for corners |
| `World/prop_rock.svg`, `prop_bush.svg`, `prop_bamboo.svg`, `prop_banana_tree.svg`, `prop_haystack.svg` | 64 | rock, berry bush, bamboo clump, banana tree, haystack |
| `Projectiles/arrow.svg`, `spear.svg`, `net.svg`, `dart.svg`, `rocket.svg` | 32 | flying up; the rocket has a small flame tail |
| `Effects/puff.svg` | 64 | grey-white smoke puff |
| `Effects/wisp.svg` | 64 | fading pale-blue wisp curl |
| `UI/star.svg` | 32 | gold star |
| `UI/rank_pip.svg` | 16 | round gem pip |
| `UI/game_icon.svg` | 512 | Guard with shield facing a wisp, no text |

## SVG authoring rules

- SVG 1.1, plain shapes and paths, solid fills; at most one gradient (the icon background).
- No filters, masks, text, external references or embedded bitmaps.
- All content inside the viewBox with about 2 px of margin; each file has a `<title>`.
- Tiles (`grass_tile`, `road_tile`) keep their edges flat so they repeat without a seam; the road runs vertically and its edge colors blend into the grass tile.

## Unity import

Every SVG is imported as a Textured Sprite by the built-in vector graphics importer (`com.unity.modules.vectorgraphics`), Sprite pivot center, 100 pixels per unit, `filterMode: 1`, `wrapMode: 1` (`0`, repeat, for the two tiles). Texture size per file: 64 for units, enemies, effects, tiles and props; 128 for the hut and the gate; 32 for projectiles and the star; 16 for the rank pip; 512 for the icon. Task 16.4 packs the sprites into `MythArmyAtlas.png` for the renderer.
