"""Ensambla los frames propios del render: python animacion_raster.py CARPETA salida.gif."""
from pathlib import Path
import sys
from PIL import Image

frames = [Image.open(path).convert("RGB") for path in sorted(Path(sys.argv[1]).glob("frame-*.png"))]
if not frames:
    raise SystemExit("No hay frames: ejecutar RasterChecks --animation primero.")
frames[0].save(sys.argv[2], save_all=True, append_images=frames[1:], duration=33, loop=0, optimize=False)
for frame in frames:
    frame.close()
