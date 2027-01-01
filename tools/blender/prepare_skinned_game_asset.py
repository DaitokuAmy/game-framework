"""Copy one rigged mesh from Source into a new Game Asset hierarchy."""

import argparse
import json
from pathlib import Path
import sys

import bpy
from mathutils import Matrix


def parse_arguments():
    """Read the source collection and output path after Blender's separator."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-collection", required=True)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--replace-game-asset", action="store_true")
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return parser.parse_args(arguments)


def add_group(collection, name, parent=None):
    """Create an empty in the game hierarchy."""
    group = bpy.data.objects.new(name, None)
    collection.objects.link(group)
    group.parent = parent
    group.empty_display_size = 0.08
    return group


def copy_object(original, collection, name, parent):
    """Copy an object and its editable data while retaining its world transform."""
    world_matrix = original.matrix_world.copy()
    result = original.copy()
    result.data = original.data.copy()
    result.name = name
    collection.objects.link(result)
    result.parent = parent
    result.parent_type = "OBJECT"
    result.matrix_parent_inverse = Matrix.Identity(4)
    result.matrix_world = world_matrix
    result.hide_set(False)
    return result


def game_bone_name(name):
    """Use the character rig's PascalCase names for Mixamo bones."""
    if not name.startswith("mixamorig:"):
        return name
    name = name.removeprefix("mixamorig:")
    return name.removesuffix("_End") + "End" if name.endswith("_End") else name


def normalize_bone_names(rig, mesh):
    """Rename the copied bones and their weight groups without touching Source."""
    names = {bone.name: game_bone_name(bone.name) for bone in rig.data.bones}
    groups = [names.get(group.name, group.name) for group in mesh.vertex_groups]
    for targets in (list(names.values()), groups):
        if len(set(targets)) != len(targets) or "" in targets:
            raise ValueError("Bone name normalization would create duplicate or empty names.")

    for original, target in names.items():
        if original != target:
            rig.data.bones[original].name = target
    # Blender may already have renamed groups bound to the armature.
    for group, target in zip(mesh.vertex_groups, groups):
        if group.name != target:
            group.name = target


def main():
    """Prepare a skinned asset for inspection in a separate Blender file."""
    args = parse_arguments()
    if not bpy.app.background or not bpy.data.filepath:
        raise RuntimeError("Open the source .blend through Blender's --background option.")
    output = args.output.resolve()
    if output.suffix.lower() != ".blend" or not output.parent.is_dir() or output.exists():
        raise ValueError("Choose a new .blend path in an existing directory.")

    scene = bpy.context.scene
    source = scene.collection.children.get("Source")
    if source is None:
        raise ValueError("The active scene has no Source collection.")
    collections = {item.name: item for item in (source, *source.children_recursive)}
    source_collection = collections.get(args.source_collection)
    if source_collection is None:
        raise ValueError(f"Collection not found under Source: {args.source_collection}")
    objects = list(source_collection.all_objects)
    rigs = [obj for obj in objects if obj.type == "ARMATURE"]
    meshes = [obj for obj in objects if obj.type == "MESH"]
    if len(rigs) != 1 or len(meshes) != 1:
        raise ValueError("Choose a source collection with one armature and one mesh.")
    original_rig, original_mesh = rigs[0], meshes[0]
    if not original_mesh.vertex_groups or not any(
        modifier.type == "ARMATURE" and modifier.object == original_rig
        for modifier in original_mesh.modifiers
    ):
        raise ValueError("The source mesh must have vertex groups and use the source armature.")

    previous = scene.collection.children.get("Game Asset")
    if previous is not None and not args.replace_game_asset:
        raise ValueError("Game Asset exists. Use --replace-game-asset to archive it in the output copy.")
    root_name = Path(bpy.data.filepath).stem
    reserved = (root_name, "geo_gp", "geo_body", "bone_gp", "rig_body")
    previous_objects = set(previous.all_objects) if previous is not None else set()
    for name in reserved:
        existing = bpy.data.objects.get(name)
        if existing is not None and existing not in previous_objects:
            raise ValueError(f"Object name is already in use outside Game Asset: {name}")

    source.hide_viewport = False
    bpy.context.view_layer.update()
    if previous is not None:
        previous.name = "Previous Game Asset"
        for obj in previous_objects:
            if obj.name in reserved:
                obj.name += "_previous"
        source.children.link(previous)
        scene.collection.children.unlink(previous)

    game = bpy.data.collections.new("Game Asset")
    scene.collection.children.link(game)
    root = add_group(game, root_name)
    geometry = add_group(game, "geo_gp", root)
    bones = add_group(game, "bone_gp", root)
    rig = copy_object(original_rig, game, "rig_body", bones)
    mesh = copy_object(original_mesh, game, "geo_body", geometry)
    for modifier in mesh.modifiers:
        if modifier.type == "ARMATURE" and modifier.object == original_rig:
            modifier.object = rig
    normalize_bone_names(rig, mesh)

    source.hide_viewport = True
    source.hide_render = True
    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    mesh.data.calc_loop_triangles()
    if "FINISHED" not in bpy.ops.wm.save_as_mainfile(filepath=str(output), copy=True):
        raise RuntimeError("Could not save the prepared Game Asset.")
    print(json.dumps({
        "output": str(output),
        "source_collection": args.source_collection,
        "triangles": len(mesh.data.loop_triangles),
        "bones": len(rig.data.bones),
        "vertex_groups": len(mesh.vertex_groups),
    }))


if __name__ == "__main__":
    main()
