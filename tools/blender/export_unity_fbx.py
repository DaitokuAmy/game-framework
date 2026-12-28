"""Combine an authored game-mesh collection and export a Unity FBX.

Run with Blender in background mode. The source .blend is never saved.
"""

import argparse
import json
from pathlib import Path
import sys
from tempfile import NamedTemporaryFile

import bpy
from bpy_extras.io_utils import axis_conversion

sys.path.insert(0, str(Path(__file__).resolve().parent))
from fbx_relative_paths import portable_fbx_paths


def parse_arguments():
    """Read exporter arguments after Blender's argument separator."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--collection", help="Defaults to Game Asset, then Low - Game Mesh.")
    parser.add_argument("--output", type=Path, help="Defaults to beside the source .blend.")
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return parser.parse_args(arguments)


def combine(collection, mesh_name):
    """Create one world-space mesh from the collection's evaluated mesh objects."""
    sources = sorted(
        (obj for obj in collection.all_objects if obj.type == "MESH"),
        key=lambda obj: obj.name,
    )
    if not sources:
        raise ValueError(f"No mesh objects in collection: {collection.name}")
    if any(obj.type == "ARMATURE" for obj in collection.all_objects) or any(
        modifier.type == "ARMATURE" for obj in sources for modifier in obj.modifiers
    ):
        raise ValueError("This exporter supports static meshes only. Use a skinned FBX workflow.")

    scene = bpy.context.scene
    depsgraph = bpy.context.evaluated_depsgraph_get()
    copies = []
    for source in sources:
        evaluated = source.evaluated_get(depsgraph)
        mesh = bpy.data.meshes.new_from_object(
            evaluated, preserve_all_data_layers=True, depsgraph=depsgraph
        )
        mesh.transform(evaluated.matrix_world)
        copy = bpy.data.objects.new(mesh_name, mesh)
        scene.collection.objects.link(copy)
        copies.append(copy)

    bpy.ops.object.select_all(action="DESELECT")
    for copy in copies:
        copy.select_set(True)
    combined = copies[0]
    bpy.context.view_layer.objects.active = combined
    if len(copies) > 1 and "FINISHED" not in bpy.ops.object.join():
        raise RuntimeError("Could not combine game meshes")
    combined.name = mesh_name
    return combined, len(sources)


def export_fbx(output):
    """Replace the destination only after Blender successfully writes the FBX."""
    with NamedTemporaryFile(suffix=".fbx", prefix=".export-", dir=output.parent, delete=False) as file:
        temporary = Path(file.name)
    try:
        with portable_fbx_paths(output):
            result = bpy.ops.export_scene.fbx(
                filepath=str(temporary),
                use_selection=True,
                object_types={"EMPTY", "MESH"},
                axis_forward="-Z",
                axis_up="Y",
                apply_unit_scale=True,
                apply_scale_options="FBX_SCALE_ALL",
                bake_space_transform=True,
                bake_anim=False,
                use_triangles=True,
                use_tspace=True,
                path_mode="RELATIVE",
                embed_textures=False,
                mesh_smooth_type="OFF",
            )
        if "FINISHED" not in result or temporary.stat().st_size == 0:
            raise RuntimeError(f"FBX export failed: {output}")
        temporary.replace(output)
    finally:
        temporary.unlink(missing_ok=True)


def build_export_hierarchy(mesh, root_name):
    """Place the combined mesh under the named model and geometry groups."""
    for name in (root_name, "geo_gp", "geo_body"):
        existing = bpy.data.objects.get(name)
        if existing is not None and existing != mesh:
            existing.name = name + "_source"

    objects = bpy.context.scene.collection.objects
    mesh.name = "geo_body"
    root = bpy.data.objects.new(root_name, None)
    group = bpy.data.objects.new("geo_gp", None)
    objects.link(root)
    objects.link(group)
    group.parent = root
    mesh.parent = group
    # Blender's FBX space bake leaves an inverse axis rotation on nested meshes.
    mesh.matrix_basis = axis_conversion(to_forward="-Z", to_up="Y").to_4x4()
    root.select_set(True)
    group.select_set(True)


def main():
    """Export one combined mesh and print a JSON summary."""
    if not bpy.app.background or not bpy.data.filepath:
        raise RuntimeError("Open the source .blend through Blender's --background option.")

    args = parse_arguments()
    source = Path(bpy.data.filepath)
    output = args.output.resolve() if args.output else source.with_suffix(".fbx")
    if output.suffix.lower() != ".fbx" or not output.parent.is_dir():
        raise ValueError("Specify an .fbx output path inside an existing directory.")

    collections = {item.name: item for item in bpy.context.scene.collection.children_recursive}
    collection_names = (args.collection,) if args.collection else ("Game Asset", "Low - Game Mesh")
    game_collection = next((collections[name] for name in collection_names if name in collections), None)
    if game_collection is None:
        raise ValueError(f"Collection not found in the active scene: {', '.join(collection_names)}")

    combined, source_meshes = combine(game_collection, source.stem)
    build_export_hierarchy(combined, source.stem)
    combined.data.calc_loop_triangles()
    export_fbx(output)
    print(json.dumps({
        "output": str(output),
        "collection": game_collection.name,
        "source_meshes": source_meshes,
        "exported_meshes": 1,
        "triangles": len(combined.data.loop_triangles),
        "material_slots": len(combined.material_slots),
    }))


if __name__ == "__main__":
    main()
