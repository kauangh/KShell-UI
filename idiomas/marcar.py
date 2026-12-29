# Copia os .cs marcando os textos visíveis com T.G/T.P e junta os idiomas em textos.gz.
import sys,os,glob,gzip
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from textos import achar
out=sys.argv[1]; os.makedirs(out,exist_ok=True)
for f in glob.glob(out+'/*.cs'): os.remove(f)
for f in sys.argv[2:]:
    s=open(f,encoding='utf-8-sig').read(); r=[];p=0
    if not f.endswith(('Textos.cs','Elevar.cs','Escolher.cs')):
        for a,b,t in achar(s): r.append(s[p:a]+('Tx.P(' if '|' in t else 'Tx.G(')+s[a:b]+')'); p=b
    open(out+'/'+os.path.basename(f),'w').write(''.join(r)+s[p:])
D=os.path.dirname(os.path.abspath(__file__))+'/'
ks=open(D+'pt.txt',encoding='utf-8').read().split('\n') if os.path.exists(D+'pt.txt') else []
p=[]
for l in 'pt en es fr it de ru zh hi ar bn id ja ko'.split():
    if os.path.exists(D+l+'.txt'):
        t=open(D+l+'.txt',encoding='utf-8').read().split('\n'); assert len(t)==len(ks),(l,len(t),len(ks)); p.append(l+'\n'+'\n'.join(t))
gzip.GzipFile(out+'/textos.gz','wb',mtime=0).write('\f'.join(p).encode())
