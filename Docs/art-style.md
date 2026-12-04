# Myth Army art style

All art is original, drawn by hand as SVG. The sources live in `Packages/com.kruchaang.mytharmy/Content/Art/` (`Units/`, `Enemies/`, `Props/`, `Fx/`, `MythArmyIcon.svg`); the PNG next to each SVG is its raster and the atlas packer (`MythArmy > Art > Pack Atlas`) packs the PNGs into `Content/MythArmyAtlas.png`.

## Look

- Top-down and cartoony: bodies are seen from above, round shapes, one bold dark outline (`#2b1b14`) on every shape.
- Team rims: the army has a warm orange rim, enemies a cool, ghostly cyan or violet rim. The rim hugs the silhouette, so the shape still reads.
- Readable at 16 to 24 px on a phone: few big shapes, flat colors, no fine detail that disappears when scaled down.
- Melee and ranged units differ by silhouette: the held item sticks out of the body (shield and short sword, two blades, bow, long spear, net, blowgun, drum, rocket).
- Cells are 64 px for bodies, the puff and props, 128 px for the school hut and the gate, 32 px for the five projectiles (arrow, spear, net, dart, rocket), the star and the rank pip.

## Content rules

- Army: Thai old-soldier clothes (pha chong kraben, a sash, a headband), no insignia of any real army.
- Enemies: original drawings of Thai folk-tale ghosts. The Krasue is a floating head with a glowing ribbon and no organs. The Yak is a big top-down giant with a club.
- No guts, no blood, no splatter, no corpses. A death is a puff of smoke or a sparkle; a ghost fades into a wisp.
- No religious objects: no spirit houses, no temple guardians, no shrines.
- The school hut is the base, the bamboo-grove gate is where the ghosts enter, the road is dirt with cart ruts on grass, with a few props (tree, bush, rock, flowers, bamboo, fence, crate).
- Nothing is taken from the reference game: no art, icon, level layout or UI look.

## Pipeline

1. Edit the SVG in `Content/Art/<folder>/`.
2. Rasterize to PNG at 4x and downscale (headless Chrome, `--default-background-color=00000000`), keeping the same file name next to the SVG.
3. Run `MythArmy > Art > Pack Atlas`; it rewrites `Content/MythArmyAtlas.png` and `Content/MythArmyAtlasRects.asset`.
4. Check the sprites on the grass color at 64, 24 and 16 px, and as black silhouettes.
