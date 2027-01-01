"""Report boundary loops and topology defects without changing the Blender file."""

import argparse
import json
import sys

import bmesh
import bpy
from mathutils import Vector


def inspect_boundaries(mesh, matrix):
    """Collect connected components of edges with only one adjoining face."""
    unvisited = {edge for edge in mesh.edges if edge.is_boundary}
    reports = []
    while unvisited:
        edges = set()
        pending = [min(unvisited, key=lambda edge: edge.index)]
        while pending:
            edge = pending.pop()
            if edge not in unvisited:
                continue
            unvisited.remove(edge)
            edges.add(edge)
            pending.extend(neighbor for vertex in edge.verts for neighbor in vertex.link_edges if neighbor in unvisited)

        vertices = {vertex for edge in edges for vertex in edge.verts}
        closed = len(vertices) >= 3 and all(
            sum(edge in edges for edge in vertex.link_edges) == 2 for vertex in vertices
        )
        coordinates = [matrix @ vertex.co for vertex in vertices]
        center = sum(coordinates, Vector()) / len(coordinates)
        faces = {edge.link_faces[0] for edge in edges}
        flaps = sorted(face.index for face in faces if len(face.edges) == 3
                       and sum(edge in edges for edge in face.edges) == 2
                       and any(edge.is_manifold for edge in face.edges))
        reports.append({
            "vertices": sorted(vertex.index for vertex in vertices),
            "edge_count": len(edges),
            "closed": closed,
            "world_center": [round(value, 6) for value in center],
            "world_perimeter": round(sum(((matrix @ edge.verts[1].co) - (matrix @ edge.verts[0].co)).length
                                         for edge in edges), 6),
            "possible_flap_faces": flaps,
            "repair_candidate": "small_boundary_patch" if closed and len(edges) <= 8 else None,
        })
    return reports


def main():
    """Print the inspected object's topology report as JSON."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--object", required=True)
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(arguments)
    obj = bpy.context.scene.objects.get(args.object)
    if not bpy.app.background or obj is None or obj.type != "MESH":
        raise ValueError("Open a .blend in background mode and specify a mesh object.")

    mesh = bmesh.new()
    try:
        mesh.from_mesh(obj.data)
        print(json.dumps({
            "object": obj.name,
            "boundary_components": inspect_boundaries(mesh, obj.matrix_world),
            "edges_with_more_than_two_faces": sum(len(edge.link_faces) > 2 for edge in mesh.edges),
            "inconsistent_winding_edges": sum(edge.is_manifold and not edge.is_contiguous for edge in mesh.edges),
        }))
    finally:
        mesh.free()


if __name__ == "__main__":
    main()
