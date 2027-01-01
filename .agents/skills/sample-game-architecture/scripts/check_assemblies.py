"""Check SampleGame Runtime assembly boundaries from the Unity project root."""

import json
from pathlib import Path
import re
import sys

RUNTIME = Path("Assets/SampleGame/Scripts/Runtime")
ENGINE = Path("Assets/SampleGameEngine/Scripts/Runtime")
NO_ENGINE = {"SampleGame.Core", "SampleGame.Domain", "SampleGame.DomainService"}
LAYERS = NO_ENGINE | {
    "SampleGame.Application",
    "SampleGame.Infrastructure",
    "SampleGame.Lifecycle",
    "SampleGame.Presentation",
    "SampleGame.View",
}


def read_definition(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def main():
    definitions = {}
    guids = {}
    errors = []
    for root in (RUNTIME, ENGINE):
        if not root.is_dir():
            sys.exit(f"Missing {root}. Run from the Unity project root.")
        for path in sorted(root.rglob("*.asmdef")):
            definition = read_definition(path)
            name = definition["name"]
            meta = Path(f"{path}.meta").read_text(encoding="utf-8-sig")
            guid = re.search(r"^guid:\s*([0-9a-fA-F]{32})\s*$", meta, re.MULTILINE)
            if not guid:
                sys.exit(f"Invalid GUID in {path}.meta")
            key = "GUID:" + guid[1].lower()
            if name in definitions or key in guids:
                sys.exit(f"Duplicate assembly name or GUID in {path}")
            definitions[name] = definition
            guids[key] = name

    def resolve(reference):
        if reference.startswith("GUID:"):
            return guids.get("GUID:" + reference[5:].lower(), reference)
        return reference

    for name in sorted(LAYERS | {"SampleGameEngine"}):
        if name not in definitions:
            errors.append(f"Missing assembly {name}")

    for name, definition in sorted(definitions.items()):
        references = {resolve(ref) for ref in definition.get("references", [])}
        layers = sorted(ref for ref in references if ref.startswith("SampleGame."))
        print(f"{name} -> {', '.join(layers) or '-'}")
        if name in {"SampleGame.View", "SampleGameEngine"} and layers:
            errors.append(f"{name} must not reference {', '.join(layers)}")
        if name in NO_ENGINE and not definition.get("noEngineReferences"):
            errors.append(f"{name} requires noEngineReferences")
        if name in NO_ENGINE and "SampleGameEngine" in references:
            errors.append(f"{name} must not reference SampleGameEngine")

    # Feature folders join the assembly defined for the corresponding Common layer.
    for folder in sorted(RUNTIME.glob("*/*")):
        if not folder.is_dir() or folder.parent.name == "Common":
            continue
        expected = f"SampleGame.{folder.name}"
        if expected not in LAYERS or not any(folder.rglob("*.cs")):
            continue
        refs = list(folder.glob("*.asmref"))
        if len(refs) != 1 or any(folder.glob("*.asmdef")):
            errors.append(f"{folder} needs one .asmref to {expected}")
            continue
        actual = resolve(read_definition(refs[0])["reference"])
        if actual != expected:
            errors.append(f"{refs[0]} targets {actual}, expected {expected}")

    for error in errors:
        print(error, file=sys.stderr)
    return int(bool(errors))


if __name__ == "__main__":
    sys.exit(main())
