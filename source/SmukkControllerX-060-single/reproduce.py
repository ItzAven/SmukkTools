"""Offline build check. Requires Python 3.9+, .NET SDK 8.0.428, and a local net48 reference package."""
import hashlib,sys,subprocess,tempfile,zipfile,shutil
from pathlib import Path
root=Path(__file__).resolve().parent
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
pkg=Path(sys.argv[1]).resolve()
if sha(pkg)!='8a7e348538e7eb91351696911689f49e3d4f63f8bab517432bbe159b8b1104a2':
    sys.exit('Expected Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3')
compiler=next(Path(row.split('[',1)[1].rstrip(']'))/'8.0.428/Roslyn/bincore/csc.dll' for row in subprocess.check_output(['dotnet','--list-sdks'],text=True).splitlines() if row.startswith('8.0.428 '))
refs='mscorlib System System.Core System.Drawing System.Windows.Forms System.Runtime.Serialization System.Xml System.IO.Compression'.split()
def build(folder):
    folder.mkdir()
    with zipfile.ZipFile(pkg) as z:
        for lib in refs:
            (folder/(lib+'.dll')).write_bytes(z.read('build/.NETFramework/v4.8/'+lib+'.dll'))
    for f in ('Icon.ico','app.manifest'):shutil.copyfile(root/f,folder/f)
    resources=['-resource:'+str(root/'vendor'/name)+',vendor.'+name for name in ['SDL3.dll','Nefarius.ViGEm.Client.dll','LICENSE.txt','THIRD-PARTY.txt']]
    files=sorted(p.name for p in (root/'src').glob('*.cs'))
    for f in files:shutil.copyfile(root/'src'/f,folder/f)
    subprocess.run(['dotnet',str(compiler),'-nologo','-deterministic+','-noconfig','-nostdlib','-langversion:4','-target:winexe','-platform:x64','-optimize+','-codepage:65001','-win32manifest:app.manifest','-win32icon:Icon.ico','-out:SmukkControllerX.exe']+['-r:'+n+'.dll' for n in refs]+resources+files,cwd=folder,check=True)
    return folder/'SmukkControllerX.exe'
with tempfile.TemporaryDirectory() as tmp:
    a=build(Path(tmp)/'one')
    b=build(Path(tmp)/'second-independent-directory')
    if a.read_bytes()!=b.read_bytes():sys.exit('Build mismatch')
    print(sha(a),' SmukkControllerX.exe')
    if '--keep' in sys.argv:
        out=root/'review-build'
        out.mkdir(exist_ok=True)
        shutil.copyfile(a,out/a.name)
