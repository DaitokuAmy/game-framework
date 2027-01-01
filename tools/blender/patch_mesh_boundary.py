"""Patch one explicitly selected small mesh boundary in the current Blender file."""

import argparse
from itertools import product
from functools import lru_cache
import json
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector


def get_loop(edges, vertex_ids):
    """Return one simple closed boundary with precisely the requested vertices."""
    boundary = [edge for edge in edges if edge.is_boundary and all(v.index in vertex_ids for v in edge.verts)]
    vertices = {vertex for edge in boundary for vertex in edge.verts}
    if {vertex.index for vertex in vertices} != vertex_ids or len(boundary) != len(vertices):
        raise ValueError("The requested vertices do not identify exactly one boundary.")
    if any(sum(edge in boundary for edge in vertex.link_edges) != 2 for vertex in vertices):
        raise ValueError("The selected boundary is not a simple loop.")
    reached = set()
    pending = [boundary[0]]
    while pending:
        edge = pending.pop()
        if edge not in reached:
            reached.add(edge)
            pending.extend(other for vertex in edge.verts for other in vertex.link_edges if other in boundary)
    if len(reached) != len(boundary):
        raise ValueError("Select a single boundary loop.")
    return boundary


def remove_flap(bm, boundary, index):
    """Remove a specifically identified triangle attached along one side."""
    bm.faces.ensure_lookup_table()
    if not 0 <= index < len(bm.faces):
        raise ValueError("The flap face index does not exist.")
    face = bm.faces[index]
    rim = [edge for edge in face.edges if edge in boundary]
    anchors = [edge for edge in face.edges if edge.is_manifold]
    if len(face.edges) != 3 or len(rim) != 2 or len(anchors) != 1:
        raise ValueError("The flap must touch two selected boundary edges and one shared edge.")
    vertices = {vertex for edge in boundary for vertex in edge.verts}
    bm.faces.remove(face)
    for edge in rim:
        bm.edges.remove(edge)
    for vertex in vertices:
        if not vertex.link_edges:
            bm.verts.remove(vertex)
    return {vertex.index for vertex in vertices if vertex.is_valid}


def triangulate_boundary(bm, boundary, neighbors):
    """Choose a triangulation with compatible winding along each boundary edge."""
    successor = {}
    for edge, face in neighbors.items():
        loop = next(loop for loop in face.loops if loop.edge == edge)
        successor[loop.link_loop_next.vert] = loop.vert
    first = min(successor, key=lambda vertex: vertex.index)
    vertices = [first]
    while len(vertices) < len(boundary):
        following = successor.get(vertices[-1])
        if following is None or following in vertices:
            raise ValueError("Boundary does not have consistent winding.")
        vertices.append(following)
    if successor.get(vertices[-1]) != first:
        raise ValueError("Boundary does not have consistent winding.")

    rim = {frozenset(edge.verts): face.normal.copy() for edge, face in neighbors.items()}
    reference = sum(rim.values(), Vector()).normalized()

    @lru_cache(None)
    def solve(start, end):
        if end - start < 2:
            return 0.0, ()
        best = None
        for split in range(start + 1, end):
            triangle = (vertices[start], vertices[split], vertices[end])
            a, b, c = triangle
            normal = (b.co - a.co).cross(c.co - a.co)
            if normal.length_squared <= 1e-20:
                continue
            normal.normalize()
            alignment = normal.dot(reference)
            if alignment <= 0:
                continue
            for left, right in ((a, b), (b, c), (c, a)):
                edge_normal = rim.get(frozenset((left, right)))
                if edge_normal is not None:
                    agreement = normal.dot(edge_normal)
                    if agreement <= 0:
                        break
                    alignment += agreement
                elif bm.edges.get((left, right)) is not None:
                    break
            else:
                left_result = solve(start, split)
                right_result = solve(split, end)
                if left_result is not None and right_result is not None:
                    score = alignment + left_result[0] + right_result[0]
                    if best is None or score > best[0]:
                        best = score, (*left_result[1], triangle, *right_result[1])
        return best

    result = solve(0, len(vertices) - 1)
    if result is None:
        raise ValueError("No triangulation fits the rim without folding.")
    return [bm.faces.new(triangle) for triangle in result[1]]


def fill_boundary(bm, boundary, bridge_uv_seam=False):
    """Fill the boundary, inheriting neighboring material, UV and smoothing data."""
    neighbors = {edge: edge.link_faces[0] for edge in boundary}
    faces = set(neighbors.values())
    materials = {face.material_index for face in faces}
    if len(materials) != 1:
        raise ValueError("Boundary crosses material slots and needs a manual patch.")
    smooth = sum(face.smooth for face in faces) * 2 >= len(faces)
    uv_values = {}
    uv_layers = list(bm.loops.layers.uv.values())
    for uv_layer in uv_layers:
        samples = {}
        for edge, face in neighbors.items():
            for vertex in edge.verts:
                loop = next(loop for loop in face.loops if loop.vert == vertex)
                samples.setdefault(vertex, []).append(loop[uv_layer].uv.copy())
        for vertex, values in samples.items():
            if not bridge_uv_seam and any((uv - values[0]).length > 0.004 for uv in values[1:]):
                raise ValueError(f"Boundary crosses a UV seam at vertex {vertex.index}.")
            uv_values[uv_layer.name, vertex] = sum(values, Vector((0, 0))) / len(values)
        if bridge_uv_seam:
            # Retain a coherent nearby UV chart for the new faces without editing the rim.
            vertices = sorted(samples, key=lambda vertex: vertex.index)
            indices = {vertex: index for index, vertex in enumerate(vertices)}
            choices = [list({tuple(uv): uv for uv in samples[vertex]}.values()) for vertex in vertices]
            links = [(indices[edge.verts[0]], indices[edge.verts[1]]) for edge in boundary]
            mapping = min(product(*choices), key=lambda values: sum(
                (values[a] - values[b]).length_squared for a, b in links
            ))
            uv_values.update({(uv_layer.name, vertex): uv for vertex, uv in zip(vertices, mapping)})

    if bridge_uv_seam:
        added = triangulate_boundary(bm, boundary, neighbors)
    else:
        added = bmesh.ops.holes_fill(bm, edges=boundary, sides=len(boundary))["faces"]
        if len(added) != 1:
            raise RuntimeError("The selected boundary could not be filled.")
        if len(added[0].verts) > 3:
            added = bmesh.ops.triangulate(bm, faces=added, quad_method="BEAUTY", ngon_method="BEAUTY")["faces"]
    bm.normal_update()
    new_faces = set(added)
    for edge, neighbor in neighbors.items():
        patch = next((face for face in edge.link_faces if face in new_faces), None)
        if patch is None or not edge.is_contiguous or patch.normal.dot(neighbor.normal) <= 0:
            raise ValueError("Patch would fold against a neighboring face; inspect the boundary for a flap.")
    for face in added:
        face.material_index = next(iter(materials))
        face.smooth = smooth
        for loop in face.loops:
            for uv_layer in uv_layers:
                loop[uv_layer].uv = uv_values[uv_layer.name, loop.vert]
    return len(added)


def patch_mesh(mesh, vertex_ids, flap, bridge_uv_seam=False):
    """Apply the patch while preserving custom normals on untouched face corners."""
    normals = {}
    vertex_normals = {}
    if mesh.has_custom_normals:
        for polygon in mesh.polygons:
            key = frozenset(polygon.vertices)
            for index in polygon.loop_indices:
                vertex_id = mesh.loops[index].vertex_index
                normal = mesh.corner_normals[index].vector.copy()
                normals[key, vertex_id] = normal
                vertex_normals.setdefault(vertex_id, Vector())
                vertex_normals[vertex_id] += normal

    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        original_vertex_ids = {vertex: vertex.index for vertex in bm.verts}
        boundary = get_loop(bm.edges, vertex_ids)
        if flap is not None:
            vertex_ids = remove_flap(bm, boundary, flap)
            boundary = get_loop(bm.edges, vertex_ids)
        faces_added = fill_boundary(bm, boundary, bridge_uv_seam)
        original_ids = [original_vertex_ids[vertex] for vertex in bm.verts]
        bm.to_mesh(mesh)
    finally:
        bm.free()
    mesh.update()

    if normals:
        new_normals = [None] * len(mesh.loops)
        for polygon in mesh.polygons:
            key = frozenset(original_ids[index] for index in polygon.vertices)
            for index in polygon.loop_indices:
                vertex_id = original_ids[mesh.loops[index].vertex_index]
                new_normals[index] = normals.get((key, vertex_id), vertex_normals[vertex_id].normalized())
        mesh.normals_split_custom_set(new_normals)
    return faces_added


def main():
    """Validate the requested loop before saving the repaired input file."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--object", required=True)
    parser.add_argument("--vertices", required=True, nargs="+", type=int)
    parser.add_argument("--remove-flap-face", type=int)
    parser.add_argument("--bridge-uv-seam", action="store_true",
                        help="Allow UV seams on the rim without editing existing face UVs.")
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(arguments)
    if not bpy.app.background or not bpy.data.filepath:
        raise RuntimeError("Open the source .blend through Blender's --background option.")
    output = Path(bpy.data.filepath)
    obj = bpy.context.scene.objects.get(args.object)
    if obj is None or obj.type != "MESH" or obj.data.shape_keys:
        raise ValueError("Choose a mesh object without shape keys.")
    vertices = set(args.vertices)
    if len(vertices) != len(args.vertices) or not 3 <= len(vertices) <= 12:
        raise ValueError("Select a small boundary with 3–12 distinct vertex indices.")

    obj.data = obj.data.copy()
    added = patch_mesh(obj.data, vertices, args.remove_flap_face, args.bridge_uv_seam)
    if "FINISHED" not in bpy.ops.wm.save_as_mainfile(filepath=str(output)):
        raise RuntimeError("Could not save the repaired Blender file.")
    print(json.dumps({"output": str(output), "added_faces": added, "removed_flap": args.remove_flap_face}))


if __name__ == "__main__":
    main()
