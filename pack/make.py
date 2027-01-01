# python pack/make.py [folder with the published explorer]     makes pack/out/Onyx-<version>.zip
# Everything is taken from the last installed builds; the explorer from `dotnet publish` with its private .NET in runtime/.
import os,re,sys,shutil,zipfile,time,hashlib
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); V='1.2.0'; P=os.path.join(R,'pack'); B=os.path.join(P,'build'); O=os.path.join(P,'out'); app=sys.argv[1] if len(sys.argv)>1 else os.path.join(R,'explorer','bin','Pack')
if os.path.isdir(B): shutil.rmtree(B)
os.makedirs(B); os.makedirs(O,exist_ok=True)
def put(a,b): b=os.path.join(B,b); os.makedirs(os.path.dirname(b),exist_ok=True); shutil.copy2(a,b)
assert os.path.isfile(os.path.join(app,'Onyx.exe')) and any(f.lower()=='coreclr.dll' for _,_,fs in os.walk(os.path.join(app,'runtime')) for f in fs),'publish the explorer first'
for d,_,fs in os.walk(app):
    for f in fs:
        if not f.endswith('.pdb'): put(os.path.join(d,f),os.path.relpath(os.path.join(d,f),app))
for a,b in [('bar/out/onyx-bar.exe','bar/onyx-bar.exe'),('bar/out/onyx-guard.exe','bar/onyx-guard.exe'),('bar/out/onyx-mail.exe','bar/onyx-mail.exe'),('wall/out/onyx-wall.exe','wall/onyx-wall.exe'),('wall/depth.onnx','wall/depth.onnx'),('wall/depth-licence.txt','wall/depth-licence.txt'),('view/out/onyx-view.exe','view/onyx-view.exe'),('play/out/onyx-play.exe','play/onyx-play.exe')]: put(os.path.join(R,a),b)
for d,_,fs in os.walk(os.path.join(R,'bar','out','mail')):
    for f in fs: put(os.path.join(d,f),os.path.join('bar',os.path.relpath(os.path.join(d,f),os.path.join(R,'bar','out'))))
WEB=['firefox/Install in Firefox.cmd','firefox/install.ps1','firefox/user.js','firefox/userChrome.css','firefox/userContent.css','chrome/onyx-look/manifest.json']+['chrome/onyx-look/images/'+f for f in ('frame.png','frame-quiet.png','strip.png')]+['chrome/onyx-tab/'+f for f in ('manifest.json','tab.html','tab.css','tab.js')]+[f'chrome/onyx-tab/icons/{n}.png' for n in (16,32,48,128)]+[f'chrome/onyx-tab/_locales/{l}/messages.json' for l in ('en','lt','de')]
for f in WEB: put(os.path.join(R,'web',f),'web/'+f)   # the look for browsers, by name: Chrome writes a file of its own into the folder it has loaded
for k in sorted(os.listdir(os.path.join(R,'wall','art'))) if os.path.isdir(os.path.join(R,'wall','art')) else []:   # scenes made of prepared layers; the list comes from the sources, so that nothing old travels along
    if not os.path.isfile(os.path.join(R,'wall','art',k,'scene.hlsl')): continue
    fs=[f for f in os.listdir(os.path.join(R,'wall','art',k)) if re.fullmatch(r'0\.jpg|[1-8](-raw)?\.(jpg|png)|about\.txt',f)]; assert '0.jpg' in fs and 'about.txt' in fs,'wall/art/'+k+' lacks its small picture or about.txt'
    for f in sorted(fs): put(os.path.join(R,'wall','out','art',k,f),f'wall/art/{k}/{f}')
for f in sorted(os.listdir(os.path.join(R,'wallpapers'))):
    if f in ('1-stone.jpg','2-glass.jpg','3-dunes.jpg','4-agate.jpg','5-monolith.jpg'): put(os.path.join(R,'wallpapers',f),'wallpapers/'+f)   # by name: whatever else lies there is somebody's own
for f in os.listdir(os.path.join(R,'lang')):
    if len(f)==6 and f.endswith('.txt'): put(os.path.join(R,'lang',f),'lang/'+f)
crlf=lambda p: open(p,encoding='utf-8').read().replace('\r\n','\n').replace('\n','\r\n'); setup=b'\xef\xbb\xbf'+crlf(os.path.join(P,'setup.ps1')).lstrip('\ufeff').encode('utf-8'); open(os.path.join(B,'setup.ps1'),'wb').write(setup)   # with its mark, or old PowerShell reads it in the letters of the PC
open(os.path.join(B,'onyx.version'),'w').write(V)
# the licence and what others have made: in the installed folder and at the top of the zip (they lie in the root of the public repository, here in pack/repo)
L=R if os.path.isfile(os.path.join(R,'THIRD-PARTY.md')) else os.path.join(P,'repo'); papers={b:b'\xef\xbb\xbf'+crlf(os.path.join(L,a)).lstrip('\ufeff').encode('utf-8') for a,b in [('LICENSE','LICENSE.txt'),('LICENSE-EXCEPTION.txt','LICENSE-EXCEPTION.txt'),('THIRD-PARTY.md','THIRD-PARTY.txt')]+[('licences/'+f,'licences/'+f) for f in sorted(os.listdir(os.path.join(L,'licences')))]}
os.makedirs(os.path.join(B,'licences'),exist_ok=True)
for a,b in papers.items(): open(os.path.join(B,a),'wb').write(b)
# nothing of this computer may travel along
own=[os.environ.get('USERNAME','').encode()]; bad=[]
for d,_,fs in os.walk(B):
    for f in fs:
        p=os.path.join(d,f); b=open(p,'rb').read()
        if 'runtime' in p: continue
        for w in own:
            for s in (b'Users\\'+w,b'Users/'+w,('Users\\'+w.decode()).encode('utf-16-le'),('Users/'+w.decode()).encode('utf-16-le')):
                if w and s in b: bad.append((os.path.relpath(p,B),b[max(0,b.find(s)-30):b.find(s)+90]))
for x in bad: print('PATH OF THIS COMPUTER',x)
if bad: sys.exit(1)
inner=os.path.join(P,'files.zip')
with zipfile.ZipFile(inner,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
    for d,_,fs in os.walk(B):
        for f in sorted(fs): p=os.path.join(d,f); z.write(p,os.path.relpath(p,B).replace('\\','/'))
out=os.path.join(O,f'Onyx-{V}.zip')
with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED) as z:
    T='Onyx-'+V+'/'
    z.writestr(T+'Install Onyx.cmd',crlf(os.path.join(P,'Install Onyx.cmd')).encode('ascii')); z.writestr(T+'Read me.txt',b'\xef\xbb\xbf'+crlf(os.path.join(P,'Read me.txt')).encode('utf-8')); z.writestr(T+'Onyx/setup.ps1',setup)
    for a in ('LICENSE.txt','THIRD-PARTY.txt'): z.writestr(T+a,papers[a])
    for f in os.listdir(os.path.join(B,'lang')): z.write(os.path.join(B,'lang',f),T+'Onyx/lang/'+f)
    z.write(inner,T+'Onyx/files.zip',zipfile.ZIP_STORED)
os.remove(inner); n=sum(os.path.getsize(os.path.join(d,f)) for d,_,fs in os.walk(B) for f in fs)
print(out,round(os.path.getsize(out)/1048576,1),'MB; unpacked',round(n/1048576,1),'MB; sha256',hashlib.sha256(open(out,'rb').read()).hexdigest()); sys.exit(1 if bad else 0)
