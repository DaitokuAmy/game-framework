"""Align existing near-mirrored vertex pairs and save a separate Blender file."""

import argparse
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils.kdtree import KDTree


def parse_arguments():
    """Read the object, output path and local-space matching limits."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--object", required=True)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--max-distance", type=float, default=0.008)
    parser.add_argument("--max-z", type=float)
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(arguments)
    if not math.isfinite(args.max_distance) or args.max_distance <= 0:
        parser.error("--max-distance must be finite and greater than zero")
    if args.max_z is not None and not math.isfinite(args.max_z):
        parser.error("--max-z must be finite")
    return args


def make_tree(vertices):
    """Index vertices by their object-local coordinates."""
    tree = KDTree(len(vertices))
    for vertex in vertices:
        tree.insert(vertex.co, vertex.index)
    tree.balance()
    return tree


def mirrored(coordinate):
    """Reflect a coordinate across the object-local X=0 plane."""
    return (-coordinate.x, coordinate.y, coordinate.z)


def align_vertices(mesh, max_distance, max_z):
    """Average only mutually nearest mirrored pairs within the tolerance."""
    eligible = [vertex for vertex in mesh.vertices if max_z is None or vertex.co.z <= max_z]
    negative = [vertex for vertex in eligible if vertex.co.x < -0.0001]
    positive = [vertex for vertex in eligible if vertex.co.x > 0.0001]
    if not negative or not positive:
        return []

    left = make_tree(negative)
    right = make_tree(positive)
    pairs = []
    for vertex in positive:
        _, opposite, distance = left.find(mirrored(vertex.co))
        if distance > max_distance:
            continue
        _, matched, _ = right.find(mirrored(mesh.vertices[opposite].co))
        if matched == vertex.index:
            pairs.append((vertex.index, opposite))

    for positive_index, negative_index in pairs:
        a = mesh.vertices[positive_index].co
        b = mesh.vertices[negative_index].co
        new_coordinate = ((a.x - b.x) / 2, (a.y + b.y) / 2, (a.z + b.z) / 2)
        a[:] = new_coordinate
        b[:] = (-new_coordinate[0], new_coordinate[1], new_coordinate[2])
    mesh.update()
    return pairs


def main():
    """Apply the alignment in memory and save only to a new path."""
    args = parse_arguments()
    if not bpy.app.background or not bpy.data.filepath:
        raise RuntimeError("Open the input file with Blender's --background option.")
    output = args.output.resolve()
    if output.suffix.lower() != ".blend" or not output.parent.is_dir() or output.exists():
        raise ValueError("Choose a new .blend path in an existing directory.")
    obj = bpy.context.scene.objects.get(args.object)
    if obj is None or obj.type != "MESH" or obj.data.shape_keys:
        raise ValueError("Choose a mesh object without shape keys.")

    obj.data = obj.data.copy()
    before = [vertex.co.copy() for vertex in obj.data.vertices]
    pairs = align_vertices(obj.data, args.max_distance, args.max_z)
    if not pairs:
        raise RuntimeError("No mutually matching vertex pairs found.")
    changed = sum((vertex.co - original).length > 0.000001 for vertex, original in zip(obj.data.vertices, before))
    if "FINISHED" not in bpy.ops.wm.save_as_mainfile(filepath=str(output), copy=True):
        raise RuntimeError("Could not save the comparison file.")
    print(json.dumps({"output": str(output), "pairs": len(pairs), "vertices_changed": changed}))


if __name__ == "__main__":
    main()
