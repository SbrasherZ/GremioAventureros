"""Rebuild every model and export it as FBX into salida/<Recursos|Objetos>/.

    blender --background --factory-startup --python generar_todo.py -- [name ...]

With names, only those models are rebuilt. Each FBX is re-imported to check it
holds one mesh, a root without rotation or scale, Y up, base at the origin, and
the same dimensions it was built with.
"""
import importlib
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import comun  # noqa: E402

GROUPS = ["recursos_comida", "recursos_materiales", "recursos_monstruo", "objetos", "recursos_extra"]
OUT = os.path.join(DIR, "salida")


def verify(path, name, dims):
    """Import as raw file axes (no conversion) and check what Unity will read."""
    comun.reset_scene()
    bpy.ops.import_scene.fbx(filepath=path, use_manual_orientation=True,
                             axis_forward="Y", axis_up="Z")
    objs = list(bpy.context.scene.objects)
    assert len(objs) == 1 and objs[0].type == "MESH", [o.name for o in objs]
    o = objs[0]
    assert o.name == name, o.name
    assert max(abs(a) for a in o.rotation_euler) < 1e-4, ("root rotation", tuple(o.rotation_euler))
    s = o.matrix_world.to_scale()
    ys = [v.co.y * s.y for v in o.data.vertices]
    # Unity reads file axes: X right, Y up, Z = -Blender Y.
    raw = (o.dimensions.x, o.dimensions.y, o.dimensions.z)
    want = (dims.x, dims.z, dims.y)
    assert all(abs(a - b) < 1e-3 for a, b in zip(raw, want)), (raw, want)
    assert abs(min(ys)) < 1e-4, ("base not at y=0", min(ys))
    return tuple(round(c, 4) for c in s)


def main():
    names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    rows = []
    for g in GROUPS:
        mod = importlib.import_module(g)
        folder = os.path.join(OUT, mod.FOLDER)
        os.makedirs(folder, exist_ok=True)
        for name, build in mod.MODELS.items():
            if names and name not in names:
                continue
            comun.reset_scene()
            obj = build()
            dims = obj.dimensions.copy()
            tris = comun.triangles(obj)
            mats = [m.name for m in obj.data.materials]
            path = os.path.join(folder, name + ".fbx")
            comun.export_fbx(obj, path)
            scale = verify(path, name, dims)
            rows.append((mod.FOLDER, name, tris, mats, dims, scale))
    print("\n| carpeta | modelo | tris | materiales | x × y(alto) × z (m) |")
    print("|---|---|---|---|---|")
    for folder, name, tris, mats, d, scale in rows:
        print(f"| {folder} | {name} | {tris} | {', '.join(mats)} | "
              f"{d.x:.3f} × {d.z:.3f} × {d.y:.3f} |")
    print(f"\n{len(rows)} models exported to {OUT}; import scale seen by Blender: "
          f"{sorted(set(r[5] for r in rows))}")


if __name__ == "__main__":
    main()
