# python lang/collect.py            what is said in the sources and what each language lacks
# python lang/collect.py bar        only one part (bar wall view play cs); lists Lithuanian texts that do not go through tr/trf/trn or Say.T/F/N
# python lang/collect.py --keys     writes lang/keys.txt: every key, one a line, with its part
import re,sys,glob,os
root=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); parts={'bar':['bar/*.cpp','bar/*.h'],'wall':['wall/*.cpp','wall/*.h'],'view':['view/*.cpp','view/*.h'],'play':['play/*.cpp','play/*.h'],'cs':['explorer/*.cs'],'pack':['pack/setup.ps1']}
S=r'"((?:[^"\\\n]|\\.)*)"'; forms={'lt':3,'ru':3,'uk':3,'pl':3,'cs':3,'sk':3,'ro':3,'lv':3,'ja':1,'ko':1,'zh':1}
def plain(s): return re.sub(r'\\(["\\])',r'\1',s)
def strip(s): # comments out, texts left alone
    return re.sub(r'"(?:[^"\\\n]|\\.)*"|/\*.*?\*/|//[^\n]*',lambda m:m[0] if m[0][0]=='"' else ' ',s,flags=re.S)
keys={}; bare={}
for p,gs in parts.items():
    for g in gs:
        for f in glob.glob(root+'/'+g):
            if os.path.basename(f) in('say.h','Say.cs'): continue
            if p=='pack': # PowerShell: T 'text', and the names of the file types
                for k in re.findall(r"\bT '([^']+)'|name = '([^']+)'",open(f,encoding='utf-8-sig').read()): keys.setdefault(k[0] or k[1],set()).add(p)
                continue
            s=strip(open(f,encoding='utf-8',errors='replace').read()); said=set()
            q="(?:\\bT|\\bF)" if p=="cs" else "(?:\\btr|\\btrf)"; w="(?:\\bN)" if p=="cs" else "(?:\\btrn)"
            pat=q+r'\(\s*L?'+S+r'|'+w+r'\([^"\n]*?,\s*L?'+S+r'|'+(r'\bK' if p=='cs' else r'\bTR')+r'\(\s*L?'+S
            for m in re.finditer(pat,s): k=next(x for x in m.groups() if x is not None); keys.setdefault(plain(k),set()).add(p); said.add(k)
            # a ternary inside one call: tr(a ? L"x" : L"y")
            for m in re.finditer((r'\bT' if p=='cs' else r'\btr')+r'\(([^()]*(?:\([^()]*\)[^()]*)*)\)',s):
                for k in re.findall(S,m[1]):
                    if re.search('[A-Za-zĄ-ž]{2}',k) and k not in said and re.search(r'\?',m[1]): keys.setdefault(plain(k),set()).add(p); said.add(k)
            for k in re.findall(S,s):
                if re.search('[ąčęėįšųūžĄČĘĖĮŠŲŪŽ]',k) and k not in said: bare.setdefault(p,[]).append((os.path.basename(f),k))
only=[a for a in sys.argv[1:] if a in parts]
if '--keys' in sys.argv: open(root+'/lang/keys.txt','w',encoding='utf-8',newline='\n').write(''.join(f'{k}\t{" ".join(sorted(v))}\n' for k,v in sorted(keys.items()))); print('keys',len(keys))
for p in only or parts:
    n=sum(p in v for v in keys.values()); b=bare.get(p,[]); print(f'{p}: {n} said, {len(b)} not through tr'); 
    if only:
        for f,k in b: print('  ',f,'|',k)
if not only:
    for f in sorted(glob.glob(root+'/lang/??.txt')):
        c=os.path.basename(f)[:2]; w={}
        for l in open(f,encoding='utf-8-sig'):
            l=l.rstrip('\r\n')
            if '\t' in l and l[0]!='#': a,b=l.split('\t',1); w[a]=b
        lack=[k for k in keys if k not in w]; bad=[k for k in keys if k in w and (sorted(set(re.findall(r'\{\d\}',k)))!=sorted(set(re.findall(r'\{\d\}',w[k]))) or ('|' in k and len(w[k].split('|'))!=forms.get(c,2)))]
        print(f'{c}: {len(w)} words, lacks {len(lack)}, wrong {len(bad)}, no longer used {sum(k not in keys for k in w)}'); [print('    lacks',k) for k in lack[:0 if len(lack)>60 else 60]]; [print('    wrong',k,'->',w[k]) for k in bad[:20]]
