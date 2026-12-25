"""Stitch near-coincident mesh boundary vertices in the current Blender file."""

import argparse
from collections import Counter
import json
import math
import sys

import bmesh
import bpy
from mathutils.kdtree import KDTree


def boundary_pairs(mesh, distance):
    """Find disjoint, mutually nearest pairs that share a rim or match a seam edge."""
    edges = [edge for edge in mesh.edges if edge.is_boundary]
    vertices = sorted({vertex for edge in edges for vertex in edge.verts}, key=lambda v: v.index)
    if len(vertices) < 2:
        return {}
    tree = KDTree(len(vertices))
    for index, vertex in enumerate(vertices):
        tree.insert(vertex.co, index)
    tree.balance()
    nearest = {}
    for index, vertex in enumerate(vertices):
        matches = sorted(
            (gap, other) for _, other, gap in tree.find_range(vertex.co, distance) if other != index
        )
        if matches and (len(matches) == 1 or matches[0][0] < matches[1][0]):
            nearest[vertex] = vertices[matches[0][1]]
    mates = {vertex: mate for vertex, mate in nearest.items() if nearest.get(mate) == vertex}
    rims = {frozenset(edge.verts) for edge in edges}
    confirmed = set()
    for edge in edges:
        first, second = edge.verts
        if mates.get(first) == second:
            confirmed.update(edge.verts)
        elif first in mates and second in mates and frozenset((mates[first], mates[second])) in rims:
            confirmed.update(edge.verts)
    return {vertex: mates[vertex] for vertex in confirmed if vertex.index > mates[vertex].index}


def face_uvs(mesh):
    """Count face UV layouts without relying on mesh face or corner order."""
    layers = list(mesh.loops.layers.uv.values())
    return Counter(
        (face.material_index, tuple(sorted(
            tuple(tuple(loop[layer].uv) for layer in layers) for loop in face.loops
        )))
        for face in mesh.faces
    )


def topology(mesh):
    """Count open edges, edges with excessive adjacency, and winding conflicts."""
    return (
        sum(edge.is_boundary for edge in mesh.edges),
        sum(len(edge.link_faces) > 2 for edge in mesh.edges),
        sum(edge.is_manifold and not edge.is_contiguous for edge in mesh.edges),
    )


def safe_pairs(mesh, pairs):
    """Exclude welds that introduce over-connected edges or inconsistent winding."""
    candidates = {source.index: target.index for source, target in pairs.items()}
    bad_before = {
        frozenset(vertex.index for vertex in edge.verts)
        for edge in mesh.edges
        if len(edge.link_faces) > 2 or (edge.is_manifold and not edge.is_contiguous)
    }
    while candidates:
        trial = mesh.copy()
        try:
            trial.verts.ensure_lookup_table()
            vertices = {vertex: vertex.index for vertex in trial.verts}
            bmesh.ops.weld_verts(trial, targetmap={
                trial.verts[source]: trial.verts[target] for source, target in candidates.items()
            })
            unsafe = set()
            for edge in trial.edges:
                if len(edge.link_faces) > 2 or (edge.is_manifold and not edge.is_contiguous):
                    ids = frozenset(vertices[vertex] for vertex in edge.verts)
                    if ids not in bad_before:
                        unsafe.update(ids)
            rejected = {source for source, target in candidates.items() if target in unsafe}
            if not unsafe:
                break
            if not rejected:
                raise ValueError("Could not isolate the welds that would damage topology.")
            for source in rejected:
                del candidates[source]
        finally:
            trial.free()
    return {source: target for source, target in pairs.items() if source.index in candidates}


def stitch_mesh(data, distance):
    """Apply a stitch only if topology improves and existing face UVs are retained."""
    if not math.isfinite(distance) or distance <= 0:
        raise ValueError("Distance must be finite and positive in mesh-local units.")
    mesh = bmesh.new()
    try:
        mesh.from_mesh(data)
        before = topology(mesh)
        candidates = boundary_pairs(mesh, distance)
        pairs = safe_pairs(mesh, candidates)
        report = {
            "pairs": len(pairs),
            "skipped_pairs": len(candidates) - len(pairs),
            "open_edges_before": before[0],
            "open_edges_after": before[0],
        }
        if not pairs:
            return report

        original_uvs = face_uvs(mesh)
        deform = mesh.verts.layers.deform.active
        if deform is not None:
            for source, target in pairs.items():
                current = target[deform]
                other = source[deform]
                for group in set(current.keys()) | set(other.keys()):
                    current[group] = (current.get(group, 0.0) + other.get(group, 0.0)) * 0.5

        bmesh.ops.weld_verts(mesh, targetmap=pairs)
        after = topology(mesh)
        if after[0] >= before[0] or after[1] > before[1] or after[2] > before[2]:
            raise ValueError(f"Stitch did not improve topology: {before} -> {after}.")
        if face_uvs(mesh) - original_uvs:
            raise ValueError("Stitch changed UV corners on surviving faces.")
        report["open_edges_after"] = after[0]
        mesh.to_mesh(data)
        data.update()
        return report
    finally:
        mesh.free()


def main():
    """Preview the stitch, or apply it and save the existing Blender file."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--object", required=True)
    parser.add_argument("--distance", required=True, type=float, help="Maximum gap in mesh-local units.")
    parser.add_argument("--apply", action="store_true")
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(arguments)
    obj = bpy.context.scene.objects.get(args.object)
    if not bpy.app.background or not bpy.data.filepath or obj is None or obj.type != "MESH" or obj.data.shape_keys:
        raise ValueError("Open a saved .blend in background mode and choose a mesh without shape keys.")

    candidate = obj.data.copy()
    try:
        report = stitch_mesh(candidate, args.distance)
        if args.apply and report["pairs"]:
            obj.data = candidate
            if "FINISHED" not in bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath):
                raise RuntimeError("Could not save the stitched mesh.")
        print(json.dumps(report | {"saved": bool(args.apply and report["pairs"])}))
    finally:
        if not candidate.users:
            bpy.data.meshes.remove(candidate)


if __name__ == "__main__":
    main()
