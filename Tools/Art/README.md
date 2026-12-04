# Art rasterizing

The SVG files under `Packages/com.kruchaang.mytharmy/Content/Art/` are the sources. `raster.py` renders every SVG listed in `order.json` (folder, name, width, height) with headless Google Chrome at 4x and downscales it to the PNG next to the SVG.

```bash
python3 Tools/Art/raster.py
```

Needs Google Chrome in `/Applications` and Pillow (`pip3 install pillow`). Then run **MythArmy → Art → Pack Atlas** in the Editor to rebuild `Content/MythArmyAtlas.png` and the rect table.
