"""Create a cached WebP preview from a local production asset."""
import os
import sys
from pathlib import Path
from tempfile import NamedTemporaryFile

from PIL import Image

source, target, limit = sys.argv[1:]
with Image.open(source) as image:
    image.thumbnail((int(limit), int(limit)), Image.Resampling.LANCZOS)
    with NamedTemporaryFile(dir=Path(target).parent, delete=False) as temp:
        temp_path = Path(temp.name)
    try:
        image.save(temp_path, "WEBP", quality=91)
        os.replace(temp_path, target)
    finally:
        temp_path.unlink(missing_ok=True)
