# Compiles Core, Game, tests and Editor with Roslyn outside Unity, from the csproj files Unity generated.
# Usage: python compilar.py [Assembly ...]   (OUT=<dir> chooses the output folder)
import os,re,subprocess,glob,sys
J=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Juego')); out=os.environ.get('OUT') or os.path.join(os.environ.get('TEMP','.'),'gremio_build'); os.makedirs(out,exist_ok=True)
sdk=sorted(glob.glob(r'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll'))[-1]
built={}
def build(proj):
    x=open(os.path.join(J,proj+'.csproj'),encoding='utf-8').read()
    src=re.findall(r'<Compile Include="([^"]+)"',x)
    if proj=='AdventurersGuild.Core.Tests':
        have={x.replace('/',os.sep).lower() for x in src}
        for f in glob.glob(os.path.join(J,'Assets','Tests','*.cs')):
            rel=os.path.relpath(f,J)
            if rel.lower() not in have: src.append(rel); print('  extra',rel)
    extra_dir={'AdventurersGuild.Core':'Core','AdventurersGuild.Game':'Game'}.get(proj)
    if extra_dir:  # new scripts Unity has not listed yet
        have={x.replace('/',os.sep).lower() for x in src}
        for f in glob.glob(os.path.join(J,'Assets','Scripts',extra_dir,'**','*.cs'),recursive=True):
            rel=os.path.relpath(f,J)
            if rel.lower() not in have: src.append(rel); print('  extra',rel)
    src=[x for x in src if os.path.exists(os.path.join(J,x))]  # deleted files linger in a stale csproj
    refs=re.findall(r'<HintPath>([^<]+)</HintPath>',x)
    prefs=re.findall(r'<ProjectReference Include="([^"]+)\.csproj"',x)
    defs=re.search(r'<DefineConstants>([^<]+)<',x).group(1)
    refs=[r if os.path.isabs(r) else os.path.join(J,r) for r in refs]
    # replace Unity-built project dlls by freshly built ones
    for p in prefs:
        n=os.path.basename(p)
        refs=[r for r in refs if os.path.basename(r)!=n+'.dll']
        refs.append(built.get(n, os.path.join(out,n+'.dll')))
    dll=os.path.join(out,proj+'.dll')
    rsp=os.path.join(out,proj+'.rsp')
    with open(rsp,'w',encoding='utf-8') as f:
        f.write('-target:library\n-nologo\n-langversion:9.0\n-nostdlib+\n-nowarn:CS0169,CS0649,CS0414,CS1701,CS1702,CS8632\n-out:"%s"\n-define:"%s"\n'%(dll,defs))
        for r in refs: f.write('-r:"%s"\n'%r)
        for s in src: f.write('"%s"\n'%os.path.join(J,s))
    r=subprocess.run(['dotnet',sdk,'@'+rsp],capture_output=True,text=True)
    errs=[l for l in r.stdout.splitlines() if ': error' in l or l.startswith('error')]  # a missing reference has no file
    warns=[l for l in r.stdout.splitlines() if ': warning' in l]
    print(proj,'errors',len(errs),'warnings',len(warns))
    for l in errs[:30]: print('  ',l)
    if '-w' in sys.argv:
        for l in warns: print('  W',l)
    built[proj]=dll
for p in sys.argv[1:] if len([a for a in sys.argv[1:] if not a.startswith('-')]) else ['AdventurersGuild.Core','AdventurersGuild.Game','AdventurersGuild.Core.Tests','AdventurersGuild.PlayModeTests','Assembly-CSharp','Assembly-CSharp-Editor']:
    if p.startswith('-'): continue
    build(p)
