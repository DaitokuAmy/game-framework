"""Keep Blender's FBX media links portable without rewriting geometry data."""

from contextlib import contextmanager
import ntpath
import posixpath
from struct import pack, unpack

from io_scene_fbx import data_types, encode_bin


def _walk(element):
    yield element
    for child in element.elems:
        yield from _walk(child)


def _string(element, index):
    if element.props_type[index] == data_types.STRING:
        return element.props[index][4:]
    return None


def _set_string(element, index, value):
    element.props[index] = pack("<I", len(value)) + value


def _absolute(path):
    return bool(ntpath.splitdrive(path)[0]) or path.startswith((b"/", b"\\"))


def _local_tga(relative, output):
    filename = ntpath.basename(relative).decode("utf-8")
    stem, extension = posixpath.splitext(filename)
    if not extension:
        return None
    candidates = [stem + ".tga"]
    if "basecolor" in stem.casefold() and output.stem.startswith("mdl_"):
        candidates.append("tex_" + output.stem[4:] + "_body_BM.tga")
    for candidate in candidates:
        if output.with_name(candidate).is_file():
            return candidate.encode("utf-8")
    return None


def _relative_media_paths(elements, output):
    """Use the exporter's relative media paths for every copy of the same reference."""
    references = {}
    for element in elements:
        if element.id not in (b"Texture", b"Video"):
            continue
        filenames = [
            child for child in element.elems
            if child.id in (b"FileName", b"Filename", b"RelativeFilename")
        ]
        relative = next(
            (_string(child, 0) for child in filenames if child.id == b"RelativeFilename"),
            b"",
        ) or b""
        if _absolute(relative):
            # A relative path cannot span Windows drives. Keep a sibling file reference.
            relative = ntpath.basename(relative)
        if not relative:
            continue
        relative = relative.replace(b"\\", b"/")
        relative = _local_tga(relative, output) or relative
        for child in filenames:
            previous = _string(child, 0)
            if previous:
                references[previous] = relative
                _set_string(child, 0, relative)
    return references


def _clean_paths(root, output):
    elements = list(_walk(root))
    references = _relative_media_paths(elements, output)
    for element in elements:
        if element.id != b"P" or len(element.props) < 5:
            continue
        field = _string(element, 0)
        value = _string(element, 4)
        if not value or not _absolute(value):
            continue
        if field in (b"Path", b"DocumentUrl", b"SrcDocumentUrl") or (
            field and field.endswith((b"|FileName", b"|ApplicationNativeFile"))
        ):
            relative = references.get(value, posixpath.basename(value.replace(b"\\", b"/")))
            _set_string(element, 4, relative)


def _normalize_bone_scales(root):
    """Snap unit-scale LimbNode transforms without changing authored scaling."""
    unit_scale_tolerance = 1e-6
    for model in _walk(root):
        if model.id != b"Model" or len(model.props) < 3 or _string(model, 2) != b"LimbNode":
            continue
        properties = next((child for child in model.elems if child.id == b"Properties70"), None)
        if properties is None:
            continue
        for prop in properties.elems:
            if prop.id != b"P" or len(prop.props) != 7 or _string(prop, 0) != b"Lcl Scaling":
                continue
            if not all(kind == data_types.FLOAT64 for kind in prop.props_type[4:7]):
                continue
            scales = [unpack("<d", value)[0] for value in prop.props[4:7]]
            if all(abs(value - 1.0) <= unit_scale_tolerance for value in scales):
                prop.props[4:7] = [pack("<d", 1.0)] * 3


@contextmanager
def portable_fbx_paths(output, *, normalize_bone_scales=False):
    """Normalize export metadata immediately before Blender serializes the tree."""
    write_fbx = encode_bin.write

    def write_portable(filepath, root, version):
        _clean_paths(root, output)
        if normalize_bone_scales:
            _normalize_bone_scales(root)
        return write_fbx(filepath, root, version)

    encode_bin.write = write_portable
    try:
        yield
    finally:
        encode_bin.write = write_fbx
