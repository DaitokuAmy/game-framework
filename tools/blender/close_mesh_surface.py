"""Close all boundary cycles on a mesh intended to have a sealed surface."""

import argparse
import json
from pathlib import Path
import runpy
import sys

import bmesh
import bpy
from mathutils import Vector

TOOLS = Path(__file__).resolve().parent
triangulate_boundary = runpy.run_path(str(TOOLS / "patch_mesh_boundary.py"))["triangulate_boundary"]
topology = runpy.run_path(str(TOOLS / "stitch_mesh_boundaries.py"))["topology"]


def discard_fragments(mesh, limit):
    """Remove only open, disconnected face components below the requested size."""
    if not limit:
        return 0
    pending = set(mesh.faces)
    fragments = []
    while pending:
        face = pending.pop()
        component = [face]
        for face in component:
            for edge in face.edges:
                for neighbor in edge.link_faces:
                    if neighbor in pending:
                        pending.remove(neighbor)
                        component.append(neighbor)
        if len(component) <= limit and any(edge.is_boundary for face in component for edge in face.edges):
            fragments.extend(component)
    bmesh.ops.delete(mesh, geom=fragments, context="FACES")
    orphaned = [vertex for vertex in mesh.verts if not vertex.link_faces]
    bmesh.ops.delete(mesh, geom=orphaned, context="VERTS")
    return len(fragments)


def boundary_cycles(mesh):
    """Decompose oriented edges into simple cycles, including at shared vertices."""
    outgoing = {}
    for edge in mesh.edges:
        if edge.is_boundary:
            loop = next(loop for loop in edge.link_faces[0].loops if loop.edge == edge)
            outgoing.setdefault(loop.link_loop_next.vert, []).append(loop)
    cycles = []
    while outgoing:
        start = min(outgoing, key=lambda vertex: vertex.index)
        position = {start: 0}
        vertices = [start]
        path = []
        while True:
            current = vertices[-1]
            if current not in outgoing:
                raise ValueError("Boundary has inconsistent orientation.")
            loop = outgoing[current].pop()
            if not outgoing[current]:
                del outgoing[current]
            path.append(loop)
            following = loop.vert
            if following in position:
                split = position[following]
                cycles.append(path[split:])
                for previous in path[:split]:
                    outgoing.setdefault(previous.link_loop_next.vert, []).append(previous)
                break
            position[following] = len(vertices)
            vertices.append(following)
    return cycles


def cap_center(mesh, cycle):
    """Make a compact patch around an interior point and blend its skin weights."""
    vertices = [loop.link_loop_next.vert for loop in cycle]
    mean = sum((vertex.co for vertex in vertices), Vector()) / len(vertices)
    normal = sum((loop.face.normal for loop in cycle), Vector()).normalized()
    radius = max((vertex.co - mean).length for vertex in vertices)
    points = [mean + normal * radius * offset for offset in (0, .05, -.05, .15, -.15, .35, -.35)]
    points.extend(mean.lerp(vertex.co, .15) for vertex in vertices)

    def score(point):
        alignments = []
        for loop in cycle:
            a, b = loop.link_loop_next.vert.co, loop.vert.co
            cross = (b - a).cross(point - a)
            if cross.length_squared <= 1e-20:
                return (-2.0, -2.0)
            alignments.append(cross.normalized().dot(loop.face.normal))
        return min(alignments), sum(alignments)

    position = max(points, key=score)
    if score(position)[0] <= -2:
        raise ValueError("Boundary is too degenerate to cap.")
    center = mesh.verts.new(position)
    deform = mesh.verts.layers.deform.active
    if deform is not None:
        weights = center[deform]
        for vertex in vertices:
            for group, weight in vertex[deform].items():
                weights[group] = weights.get(group, 0.0) + weight / len(vertices)
    faces = [mesh.faces.new((loop.link_loop_next.vert, loop.vert, center)) for loop in cycle]
    return faces, center


def finish_cap(mesh, cycle, faces, center):
    """Fill new UV corners from the rim while retaining the original surfaces."""
    layer_values = {}
    for layer in mesh.loops.layers.uv.values():
        samples = {}
        for loop in cycle:
            for corner in (loop, loop.link_loop_next):
                samples.setdefault(corner.vert, []).append(corner[layer].uv.copy())
        values = tuple(uv for corners in samples.values() for uv in corners)
        anchor = min(values, key=lambda uv: sum(min((uv - other).length_squared
                     for other in corners) for corners in samples.values()))
        mapped = {vertex: min(corners, key=lambda uv: (uv - anchor).length_squared)
                  for vertex, corners in samples.items()}
        if center is not None:
            mapped[center] = sum(mapped.values(), Vector((0, 0))) / len(mapped)
        layer_values[layer] = mapped

    for face in faces:
        neighbors = [loop.face for loop in cycle if loop.edge in face.edges]
        if not neighbors:
            neighbors = [min(cycle, key=lambda loop: (
                loop.edge.verts[0].co.lerp(loop.edge.verts[1].co, .5) - face.calc_center_median()
            ).length_squared).face]
        face.material_index = neighbors[0].material_index
        face.smooth = neighbors[0].smooth
        for loop in face.loops:
            for layer, mapped in layer_values.items():
                loop[layer].uv = mapped[loop.vert]


def close_surface(data, fragment_limit=0):
    """Seal a mesh copy and validate that no open edge or winding conflict remains."""
    mesh = bmesh.new()
    try:
        mesh.from_mesh(data)
        before = topology(mesh)
        if before[1:] != (0, 0):
            raise ValueError("Resolve existing over-connected edges or inconsistent winding first.")
        original_normals = {}
        if data.has_custom_normals:
            original_normals = {
                (frozenset(poly.vertices), data.loops[index].vertex_index): data.corner_normals[index].vector.copy()
                for poly in data.polygons for index in poly.loop_indices
            }
        original_ids = {vertex: vertex.index for vertex in mesh.verts}
        removed = discard_fragments(mesh, fragment_limit)
        cycles = boundary_cycles(mesh)
        fallback_count = 0
        new_faces = []
        for cycle in cycles:
            neighbors = {loop.edge: loop.face for loop in cycle}
            center = None
            try:
                faces = triangulate_boundary(mesh, list(neighbors), neighbors)
            except ValueError:
                faces, center = cap_center(mesh, cycle)
                fallback_count += 1
            new_faces.extend(faces)
            finish_cap(mesh, cycle, faces, center)
        mesh.normal_update()
        after = topology(mesh)
        if (after != (0, 0, 0) or any(not vertex.is_manifold for vertex in mesh.verts)
                or any(face.calc_area() <= 1e-10 for face in new_faces)):
            raise ValueError(f"Could not create a sealed surface: {after}.")
        ids = [original_ids.get(vertex, -1) for vertex in mesh.verts]
        mesh.to_mesh(data)
        data.update()
        if original_normals:
            normals = [None] * len(data.loops)
            for face in data.polygons:
                key = frozenset(ids[index] for index in face.vertices)
                for index in face.loop_indices:
                    vertex = data.loops[index].vertex_index
                    normals[index] = original_normals.get((key, ids[vertex]), data.corner_normals[index].vector)
            data.normals_split_custom_set(normals)
        return {
            "open_edges_before": before[0],
            "open_edges_after": after[0],
            "closed_cycles": len(cycles),
            "interior_vertex_caps": fallback_count,
            "removed_fragment_faces": removed,
        }
    finally:
        mesh.free()


def main():
    """Preview full closure, or save it directly into the open Blender file."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--object", required=True)
    parser.add_argument("--discard-open-fragments", type=int, default=0, metavar="MAX_FACES")
    parser.add_argument("--apply", action="store_true")
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(arguments)
    obj = bpy.context.scene.objects.get(args.object)
    if not bpy.app.background or not bpy.data.filepath or obj is None or obj.type != "MESH" or obj.data.shape_keys:
        raise ValueError("Open a saved .blend in background mode and choose a mesh without shape keys.")
    if args.discard_open_fragments < 0:
        raise ValueError("Fragment face limit must be nonnegative.")
    candidate = obj.data.copy()
    try:
        report = close_surface(candidate, args.discard_open_fragments)
        saved = args.apply and bool(report["open_edges_before"])
        if saved:
            obj.data = candidate
            if "FINISHED" not in bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath):
                raise RuntimeError("Could not save the sealed surface.")
        print(json.dumps(report | {"saved": saved}))
    finally:
        if not candidate.users:
            bpy.data.meshes.remove(candidate)


if __name__ == "__main__":
    main()
