"""Give new closure faces a padded UV atlas sampled from the existing rim."""

from collections import defaultdict
from math import ceil, sqrt

import bpy
import numpy as np


def surface_key(mesh, polygon):
    """Identify an unchanged polygon even when unrelated vertices were removed."""
    return frozenset(tuple(mesh.vertices[index].co) for index in polygon.vertices)


def rim_samples(mesh, patches, uv_layer):
    """Collect UV samples from original faces along the edges of new faces."""
    edge_samples = defaultdict(list)
    vertex_samples = defaultdict(list)
    for polygon in mesh.polygons:
        if polygon.index in patches:
            continue
        loops = list(polygon.loop_indices)
        for index, current in enumerate(loops):
            following = loops[(index + 1) % len(loops)]
            vertices = mesh.loops[current].vertex_index, mesh.loops[following].vertex_index
            coords = {vertex: tuple(uv_layer.uv[corner].vector)
                      for vertex, corner in zip(vertices, (current, following))}
            edge_samples[frozenset(vertices)].append(coords)
            vertex_samples[vertices[0]].append(coords[vertices[0]])
    return edge_samples, vertex_samples


def texture_caps(mesh, reference, source_image, material_name, tile_size=24):
    """Assign an isolated UV tile to each new triangle and fill it with rim colors."""
    original = {surface_key(reference, polygon) for polygon in reference.polygons}
    patches = {polygon.index for polygon in mesh.polygons if surface_key(mesh, polygon) not in original}
    if not patches:
        raise ValueError("No new closure faces were found.")
    if any(len(mesh.polygons[index].vertices) != 3 for index in patches):
        raise ValueError("Closure faces must be triangles.")
    uv_layer = mesh.uv_layers.active
    edges, vertices = rim_samples(mesh, patches, uv_layer)
    width, height = source_image.size
    source = np.empty(width * height * 4, dtype=np.float32)
    source_image.pixels.foreach_get(source)
    source = source.reshape(height, width, 4)

    def sample(uv):
        x = min(width - 1, max(0, int(uv[0] * width)))
        y = min(height - 1, max(0, int(uv[1] * height)))
        return source[y, x]

    colors_by_face = {}
    inferred_colors = defaultdict(list)
    for index in sorted(patches):
        polygon = mesh.polygons[index]
        colors = defaultdict(list)
        for edge in polygon.edge_keys:
            for coords in edges[frozenset(edge)]:
                for vertex, uv in coords.items():
                    colors[vertex].append(sample(uv))
        colors_by_face[index] = colors
        for vertex, samples in colors.items():
            inferred_colors[vertex].extend(samples)

    # Propagate rim color into any shared center vertices inside each cap.
    for index in sorted(patches):
        polygon = mesh.polygons[index]
        known = [sample(uv) for vertex in polygon.vertices for uv in vertices[vertex]]
        if known:
            color = np.mean(known, axis=0)
            for vertex in polygon.vertices:
                if not vertices[vertex]:
                    inferred_colors[vertex].append(color)

    side = ceil(sqrt(len(patches)))
    size = side * tile_size
    pixels = np.zeros((size, size, 4), dtype=np.float32)
    pixels[:, :, 3] = 1
    grid_y, grid_x = np.mgrid[:tile_size, :tile_size]
    corners = ((3, 3), (tile_size - 4, 3), (3, tile_size - 4))
    u = (grid_x - corners[0][0]) / (corners[1][0] - corners[0][0])
    v = (grid_y - corners[0][1]) / (corners[2][1] - corners[0][1])
    weights = np.maximum(np.stack((1 - u - v, u, v), axis=-1), 0)
    weights /= weights.sum(axis=-1, keepdims=True)
    pending_uvs = {}
    for tile, index in enumerate(sorted(patches)):
        polygon = mesh.polygons[index]
        face_colors = colors_by_face[index]
        colors = []
        for vertex in polygon.vertices:
            available = face_colors[vertex] or inferred_colors[vertex] or [sample(uv) for uv in vertices[vertex]]
            if not available:
                raise ValueError(f"Closure face {index} has no nearby original texture sample.")
            colors.append(np.mean(available, axis=0))
        x, y = (tile % side) * tile_size, (tile // side) * tile_size
        pixels[y:y + tile_size, x:x + tile_size] = weights @ np.stack(colors)
        for loop, (u, v) in zip(polygon.loop_indices, corners):
            pending_uvs[loop] = ((x + u + .5) / size, (y + v + .5) / size)

    image = bpy.data.images.new(material_name + "_BM", width=size, height=size, alpha=False)
    image.colorspace_settings.name = source_image.colorspace_settings.name
    image.pixels.foreach_set(pixels.ravel())
    image.update()
    image.pack()
    material = bpy.data.materials.new(material_name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = 0.85
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    material_slot = len(mesh.materials)
    mesh.materials.append(material)
    for index in patches:
        mesh.polygons[index].material_index = material_slot
    for index, uv in pending_uvs.items():
        uv_layer.uv[index].vector = uv
    return {"textured_faces": len(patches), "atlas_size": size, "material": material.name}
