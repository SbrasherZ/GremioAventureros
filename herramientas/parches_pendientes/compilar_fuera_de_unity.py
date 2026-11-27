import os, re, subprocess, glob, sys
J = r'E:\GremioAventureros\Juego'
S = r'C:\Users\brand\AppData\Local\Temp\claude\6f342746966b3262\158bd542-f12f-4886-8e0d-fe5ff004b991\scratchpad'
V = os.path.join(S, 'vfx', 'Juego')
out = os.path.join(S, 'build'); os.makedirs(out, exist_ok=True)
def parse(csproj):
    x = open(os.path.join(J, csproj), encoding='utf-8').read()
    src = re.findall(r'<Compile Include="([^"]+)"', x)
    refs = re.findall(r'<HintPath>([^<]+)</HintPath>', x)
    defs = re.search(r'<DefineConstants>([^<]+)<', x).group(1)
    return src, refs, defs
def build(csproj, name, extra_src, extra_refs):
    src, refs, defs = parse(csproj)
    files = []
    for s in src:
        v = os.path.join(V, s)
        files.append(v if os.path.exists(v) else os.path.join(J, s))
    files += extra_src
    refs = [r if os.path.isabs(r) else os.path.join(J, r) for r in refs] + extra_refs
    rsp = os.path.join(out, name + '.rsp')
    with open(rsp, 'w', encoding='utf-8') as f:
        f.write('-target:library\n-nologo\n-langversion:9.0\n-nostdlib+\n-nowarn:CS0169,CS0649,CS0414,CS1701,CS1702,CS8632\n')
        f.write('-out:"%s"\n' % os.path.join(out, name + '.dll'))
        f.write('-define:"%s"\n' % defs)
        for r in refs: f.write('-r:"%s"\n' % r)
        for s in files: f.write('"%s"\n' % s)
    return rsp, len(files)
sdk = sorted(glob.glob(r'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll'))[-1]
game_new = [os.path.join(V, 'Assets', 'Scripts', 'Game', 'CombatFx.Skills.cs')]
core = os.path.join(J, 'Library', 'ScriptAssemblies', 'AdventurersGuild.Core.dll')
rsp, n = build('AdventurersGuild.Game.csproj', 'Game', game_new, [core])
print('game files', n)
r = subprocess.run(['dotnet', sdk, '@' + rsp], capture_output=True, text=True)
lines = [l for l in (r.stdout + r.stderr).splitlines() if 'error' in l]
print('\n'.join(lines[:60])); print('exit', r.returncode, 'errors', len(lines))
if r.returncode == 0 and '--tests' in sys.argv:
    rsp, n = build('AdventurersGuild.PlayModeTests.csproj', 'Tests', [os.path.join(V, 'Assets', 'Tests', 'PlayMode', 'ArenaSkillFxGalleryTests.cs')], [core, os.path.join(out, 'Game.dll')])
    r = subprocess.run(['dotnet', sdk, '@' + rsp], capture_output=True, text=True)
    lines = [l for l in (r.stdout + r.stderr).splitlines() if 'error' in l]
    print('\n'.join(lines[:60])); print('tests exit', r.returncode, 'errors', len(lines))
