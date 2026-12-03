"""Compiles Core, Core.Tests and Game outside Unity, with the changed files of work/ over the real project."""
import glob
import os
import re
import subprocess
import sys
from pathlib import Path

J = Path(r"E:\GremioAventureros\Juego")
P = Path(__file__).parent
out = P / "build"
out.mkdir(exist_ok=True)
ONLY = sys.argv[1:]  # optional csproj names


def text(path):
    return path.read_bytes().replace(b"\r\n", b"\n")


changed = {}
for w in (P / "work" / "Juego").rglob("*.cs"):
    rel = w.relative_to(P / "work" / "Juego")
    base = P / "base" / "Juego" / rel
    if not base.exists() or text(base) != text(w):
        changed[str(rel).lower()] = w
print("changed", sorted(changed))

sdk = sorted(glob.glob(r"C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll"))[-1]
built = {}
PROJECTS = (("AdventurersGuild.Core.csproj", "assets\\scripts\\core"),
            ("AdventurersGuild.Game.csproj", "assets\\scripts\\game"),
            ("AdventurersGuild.Core.Tests.csproj", "assets\\tests"),
            ("AdventurersGuild.PlayModeTests.csproj", "assets\\tests\\playmode"))
ok = True
for csproj, new_prefix in PROJECTS:
    x = (J / csproj).read_text(encoding="utf-8")
    src = re.findall(r'<Compile Include="([^"]+)"', x)
    refs = re.findall(r"<HintPath>([^<]+)</HintPath>", x)
    defs = re.search(r"<DefineConstants>([^<]+)<", x).group(1)
    listed = {s.lower() for s in src}
    files = [str(changed.get(s.lower(), J / s)) for s in src if (J / s).exists() or s.lower() in changed]
    files += [str(w) for rel, w in changed.items()
              if rel.startswith(new_prefix) and rel not in listed and not ("playmode" in rel and not new_prefix.endswith("playmode"))]
    refs = [r if os.path.isabs(r) else str(J / r) for r in refs]
    for ref in re.findall(r'<ProjectReference Include="([^"]+)\.csproj"', x):
        refs.append(str(built.get(ref, J / "Library" / "ScriptAssemblies" / (ref + ".dll"))))
    name = csproj[:-7]
    if ONLY and name not in ONLY:
        continue
    rsp = out / (name + ".rsp")
    with open(rsp, "w", encoding="utf-8") as f:
        f.write("-target:library\n-nologo\n-langversion:9.0\n-nostdlib+\n-unsafe\n-nowarn:CS0169,CS0649,CS0414,CS1701,CS1702,CS8632\n")
        f.write('-out:"%s"\n-define:"%s"\n' % (out / (name + ".dll"), defs))
        f.writelines('-r:"%s"\n' % r for r in refs)
        f.writelines('"%s"\n' % s for s in files)
    r = subprocess.run(["dotnet", sdk, "@" + str(rsp)], capture_output=True, text=True, encoding="utf-8", errors="replace")
    errors = [line for line in (r.stdout + r.stderr).splitlines() if "error" in line]
    print(name, "files", len(files), "exit", r.returncode, "errors", len(errors))
    print("\n".join(errors[:30]).encode("ascii", "replace").decode())
    if r.returncode == 0:
        built[name] = out / (name + ".dll")
    else:
        ok = False
sys.exit(0 if ok else 1)
