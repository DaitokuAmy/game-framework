"""Detect and patch closed mesh boundaries inside a selected world-space box."""

import argparse
import json
import math
from pathlib import Path
import runpy
import sys

import bmesh
import bpy

TOOL_DIRECTORY = Path(__file__).resolve().parent
inspect_boundaries = runpy.run_path(str(TOOL_DIRECTORY / "detect_mesh_defects.py"))["inspect_boundaries"]
patch_mesh = runpy.run_path(str(TOOL_DIRECTORY / "patch_mesh_boundary.py"))["patch_mesh"]
topology = runpy.run_path(str(TOOL_DIRECTORY / "stitch_mesh_boundaries.py"))["topology"]


def inspect(data, matrix):
    """Read boundary loops and topology counts for a mesh."""
    mesh = bmesh.new()
    try:
        mesh.from_mesh(data)
        return inspect_boundaries(mesh, matrix), topology(mesh)
    finally:
        mesh.free()


def repair(candidate, matrix, bounds, bridge_uv_seam, allow_flaps):
    """Try patches on separate meshes and keep only validated improvements."""
    minimum, maximum = bounds[:3], bounds[3:]
    attempted = set()
    repaired = []
    rejected = {}
    before_count = None
    try:
        while True:
            reports, before = inspect(candidate, matrix)
            in_bounds = [report for report in reports if all(
                low <= position <= high for low, position, high in
                zip(minimum, report["world_center"], maximum)
            )]
            if before_count is None:
                before_count = len(in_bounds)
            report = next((report for report in in_bounds
                           if tuple(report["world_center"]) not in attempted), None)
            if report is None:
                remaining = [
                    report | {"reasons": rejected.get(tuple(report["world_center"]), [])}
                    for report in in_bounds
                ]
                return candidate, {
                    "boundary_count_before": before_count,
                    "boundary_count_after": len(in_bounds),
                    "repaired": repaired,
                    "remaining": remaining,
                }
            center = tuple(report["world_center"])
            attempted.add(center)
            errors = []
            if not report["closed"] or not 3 <= report["edge_count"] <= 12:
                rejected[center] = ["Boundary is not a supported closed loop."]
                continue

            flaps = [None]
            if allow_flaps:
                flaps.extend(report["possible_flap_faces"])
            for flap in flaps:
                trial = candidate.copy()
                keep_trial = False
                try:
                    added = patch_mesh(trial, set(report["vertices"]), flap, bridge_uv_seam)
                    after_reports, after = inspect(trial, matrix)
                    if len(after_reports) >= len(reports) or after[0] >= before[0] or after[1:] != before[1:]:
                        raise ValueError("Patch did not close a loop cleanly.")
                    bpy.data.meshes.remove(candidate)
                    candidate = trial
                    keep_trial = True
                    repaired.append({"center": center, "added_faces": added, "removed_flap": flap})
                    break
                except (ValueError, RuntimeError) as error:
                    errors.append(str(error))
                finally:
                    if not keep_trial:
                        bpy.data.meshes.remove(trial)
            else:
                rejected[center] = list(dict.fromkeys(errors))
    except BaseException:
        bpy.data.meshes.remove(candidate)
        raise


def main():
    """Preview eligible patches or save them into the existing Blender file."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--object", required=True)
    parser.add_argument("--bounds", type=float, nargs=6, required=True,
                        help="World-space box: MIN_X MIN_Y MIN_Z MAX_X MAX_Y MAX_Z.")
    parser.add_argument("--bridge-uv-seam", action="store_true")
    parser.add_argument("--allow-flaps", action="store_true")
    parser.add_argument("--apply", action="store_true")
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(arguments)
    obj = bpy.context.scene.objects.get(args.object)
    if not bpy.app.background or not bpy.data.filepath or obj is None or obj.type != "MESH" or obj.data.shape_keys:
        raise ValueError("Open a saved .blend in background mode and choose a mesh without shape keys.")
    if not all(map(math.isfinite, args.bounds)) or any(
        low > high for low, high in zip(args.bounds[:3], args.bounds[3:])
    ):
        raise ValueError("Bounds must be finite and ordered from minimum to maximum.")

    candidate, report = repair(obj.data.copy(), obj.matrix_world, args.bounds,
                               args.bridge_uv_seam, args.allow_flaps)
    try:
        saved = bool(args.apply and report["repaired"])
        if saved:
            obj.data = candidate
            if "FINISHED" not in bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath):
                raise RuntimeError("Could not save the repaired mesh.")
        print(json.dumps(report | {"saved": saved}))
    finally:
        if not candidate.users:
            bpy.data.meshes.remove(candidate)


if __name__ == "__main__":
    main()
