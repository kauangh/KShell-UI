# uso: tr.py < linhas "n|en|es|fr|it|de|ru|zh|hi|ar|bn|id|ja|ko"; mostra o que falta
import sys,json,os
L='en es fr it de ru zh hi ar bn id ja ko'.split(); ks=open('pt.txt').read().split('\n')
T=json.load(open('tab.json')) if os.path.exists('tab.json') else {}
if not sys.stdin.isatty():
    for l in sys.stdin.read().split('\n'):
        if not l.strip(): continue
        f=l.split('|'); n=int(f[0])
        if len(f)!=14: print('CAMPOS',len(f),l[:150]); continue
        T[ks[n]]=dict(zip(L,[x.strip() for x in f[1:]]))
json.dump(T,open('tab.json','w'),ensure_ascii=False)
for i,l in enumerate(L): open(l+'.txt','w').write('\n'.join(T.get(k,{}).get(l,'') for k in ks))
falta=[i for i,k in enumerate(ks) if k not in T]; print('faltam',len(falta))
q=int(sys.argv[1]) if len(sys.argv)>1 else 0
for i in falta[:q]: print(f'{i}|{ks[i]}')
