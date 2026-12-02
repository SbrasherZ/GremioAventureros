r"""Run one sitting variant in the author's open Blender through the MCP, in steps (an MCP call times out at 180 s).

In execute_blender_code:
    SX, VAR, STEP = "f", "tobillos", "setup"     # then "cal", then "render" (VIEWS optional: a subset of names)
    exec(open(r"E:\GremioAventureros\herramientas\blender\sentado_mcp.py", encoding="utf-8").read())
setup opens the kit (check bpy.data.is_dirty first) and reloads the modules; cal reloads the variants module,
calibrates, poses and prints the pose report; render saves <var>_pose.blend first (a long render through the MCP
once killed Blender while stitching the sheets), then the close-ups without the skirt into the variant's _cerca.
The whole log is appended to sentado_mcp_log.txt in the variant's output folder."""
import sys, importlib, io, contextlib, time, os
import bpy

D = r"E:\GremioAventureros\herramientas\blender"
if D not in sys.path:
    sys.path.insert(0, D)
STEP = globals().get("STEP", "cal")
buf = io.StringIO()
t0 = time.time()
with contextlib.redirect_stdout(buf):
    try:
        import animacion_sentarse as sn
        import animacion_sentarse_variantes as av
        if STEP == "setup":
            importlib.reload(sn)
            av = importlib.reload(av)
            bpy.app.driver_namespace["sentadoG"] = av.setup(SX)
        else:
            av = importlib.reload(sys.modules["animacion_sentarse_variantes"])
        sn, V = av.sn, av.V
        out = os.path.join(sn.ANIM, "sentarse_variantes", SX, VAR)
        os.makedirs(out, exist_ok=True)
        av.w.OUT = out
        rig, mesh, skirt, body, boot = bpy.app.driver_namespace["sentadoG"]
        if STEP == "cal":
            cal, make = av.VARIANTS[SX][VAR][:2]
            cal(rig, mesh)
            sn.STATS.update(arm=0.0, leg=0.0, pin=0.0)
            sn.pose(rig, sn.Track([(1, make())]).at(1))
            av.fl.drive_sit_keys(rig, mesh.objs)
            av.sg.contact_key(mesh.objs, rig)
            if len(av.VARIANTS[SX][VAR]) > 2:
                av.VARIANTS[SX][VAR][2](rig, mesh)
            av.pose_report(rig, mesh, VAR)
        if STEP == "render":
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "%s_pose.blend" % VAR), copy=True)
            b0 = sn.bases_of(rig)
            piv = V(0, av.CAL.get("seat_y", 0.5) * 0.6, 0.45)
            views = [("frente", 0, piv, 1.4), ("perfil", -90, piv, 1.4), ("tres_cuartos", -40, piv, 1.4),
                     ("atras_34", -150, piv, 1.4), ("mano_izq_fuera", -90, "LeftHand", 0.35),
                     ("mano_der_fuera", 90, "RightHand", 0.35), ("mano_izq_frente", 0, "LeftHand", 0.35),
                     ("mano_der_frente", 0, "RightHand", 0.35), ("mano_der_34", 40, "RightHand", 0.35)]
            views = [v for v in views if v[0] in globals().get("VIEWS", [v_[0] for v_ in views])]
            if SX == "f":
                skirt.hide_render = True
            sn.closeups(rig, [(b0, lambda: None)], [1], VAR + ("_sin_falda" if SX == "f" else ""), views)
            skirt.hide_render = False
            av.w.set_bases(rig, b0)
    except Exception:
        import traceback
        traceback.print_exc(file=sys.stdout)     # inside redirect_stdout: into the log and the MCP reply
try:
    open(os.path.join(av.w.OUT, "sentado_mcp_log.txt"), "a", encoding="utf-8").write(
        "==== %s %s %s %.0fs\n" % (SX, VAR, STEP, time.time() - t0) + buf.getvalue())
except Exception:
    pass
print(buf.getvalue()[-3000:])
