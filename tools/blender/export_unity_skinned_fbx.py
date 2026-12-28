"""Export the prepared skinned Game Asset to a Unity FBX."""

import argparse
import json
from pathlib import Path
import sys
from tempfile import NamedTemporaryFile

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from fbx_relative_paths import portable_fbx_paths


def parse_arguments():
    """Read export arguments after Blender's argument separator."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, help="Defaults to beside the source .blend.")
    parser.add_argument(
        "--axis-forward", choices=("Y", "-Y"), default="Y",
        help="FBX forward axis. Match the character's existing Unity Avatar and equipment imports.",
    )
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return parser.parse_args(arguments)


def select_game_asset(output):
    """Select the mesh, its armature, and the authored grouping objects."""
    game = bpy.context.scene.collection.children.get("Game Asset")
    if game is None:
        raise ValueError("The active scene has no Game Asset collection.")
    mesh = game.objects.get("geo_body")
    rig = game.objects.get("rig_body")
    geometry_group = game.objects.get("geo_gp")
    bone_group = game.objects.get("bone_gp")
    if mesh is None or mesh.type != "MESH" or rig is None or rig.type != "ARMATURE":
        raise ValueError("Prepare a Game Asset with geo_body and rig_body before exporting.")
    if geometry_group is None or bone_group is None:
        raise ValueError("Game Asset must contain geo_gp and bone_gp.")
    root = geometry_group.parent
    if (
        root is None or root.type != "EMPTY" or bone_group.parent != root
        or mesh.parent != geometry_group or rig.parent != bone_group
    ):
        raise ValueError("Game Asset has an unexpected geometry or bone hierarchy.")
    if not mesh.vertex_groups or not any(
        modifier.type == "ARMATURE" and modifier.object == rig for modifier in mesh.modifiers
    ):
        raise ValueError("geo_body must have skin weights and reference rig_body.")

    objects = (root, geometry_group, bone_group, mesh, rig)
    if set(objects) != set(game.all_objects):
        raise ValueError("Game Asset contains objects outside the supported skinned hierarchy.")
    collision = bpy.data.objects.get(output.stem)
    if collision is not None and collision != root:
        raise ValueError(f"The export root name is already in use: {output.stem}")
    root.name = output.stem
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    return mesh, rig


def export_fbx(output, *, axis_forward="Y"):
    """Write to a temporary file before replacing the destination."""
    with NamedTemporaryFile(suffix=".fbx", prefix=".export-skinned-", dir=output.parent, delete=False) as file:
        temporary = Path(file.name)
    try:
        with portable_fbx_paths(output, normalize_bone_scales=True):
            result = bpy.ops.export_scene.fbx(
                filepath=str(temporary),
                use_selection=True,
                object_types={"EMPTY", "MESH", "ARMATURE"},
                # Keep the bind data in Blender axes and let Unity bake the axis conversion.
                axis_forward=axis_forward,
                axis_up="Z",
                apply_unit_scale=True,
                apply_scale_options="FBX_SCALE_ALL",
                bake_space_transform=False,
                add_leaf_bones=False,
                bake_anim=False,
                use_triangles=True,
                use_tspace=True,
                path_mode="RELATIVE",
                embed_textures=False,
            )
        if "FINISHED" not in result or temporary.stat().st_size == 0:
            raise RuntimeError(f"Skinned FBX export failed: {output}")
        temporary.replace(output)
    finally:
        temporary.unlink(missing_ok=True)


def main():
    """Export without saving the Blender scene, then report the mesh and rig counts."""
    if not bpy.app.background or not bpy.data.filepath:
        raise RuntimeError("Open the source .blend through Blender's --background option.")
    args = parse_arguments()
    source = Path(bpy.data.filepath)
    output = args.output.resolve() if args.output else source.with_suffix(".fbx")
    if output.suffix.lower() != ".fbx" or not output.parent.is_dir():
        raise ValueError("Specify an .fbx output path inside an existing directory.")
    mesh, rig = select_game_asset(output)
    mesh.data.calc_loop_triangles()
    export_fbx(output, axis_forward=args.axis_forward)
    print(json.dumps({
        "output": str(output),
        "triangles": len(mesh.data.loop_triangles),
        "bones": len(rig.data.bones),
        "vertex_groups": len(mesh.vertex_groups),
    }))


if __name__ == "__main__":
    main()
