import sys,glob,re,os
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
sys.path.insert(0,R+'idiomas'); from textos import *
o=[];v=set();TIRAR=set('narrator|narrador|piwis|porsche|minecraft|steam|firefox|navegação privativa|photo|visual studio|python|claude|universal store|configuraç|USB|VPN|Wi-Fi'.split('|'))
def p(k):
    if '\\b' in k: return
    k=k.strip()
    if k and k not in v and k not in FORA and k not in TIRAR: v.add(k); o.append(k)
S=R
grupos=[['instalador/src/Setup.cs'],sorted(glob.glob(S+'casca/src/*.cs')),[S+'config/src/'+x+'.cs' for x in 'PInterface Core Ui App Casca Wifi Bt Audio Tela Mapa PSistema PDispositivos PRede PVisual PProgramas PAcesso PUpdate'.split()]]
for g in grupos:
    for f in g:
        for a,b,t in achar(open(f if f[0]=='/' else S+f).read()): p(chave(t)) if '\\b' not in t else 0
        for m in re.finditer(r'/\*~\*/"([^"]+)"',open(f if f[0]=='/' else S+f).read()):
            for z in m[1].split('|')[:1 if 'Atalhos' in m[0] or 'exe' in m[1] else 2]:
                if re.search('[a-zà-ú]{3}',z) and not re.match(r'(Ctrl|Grandes|Enormes|Data$|[A-F0-9]{4}$)',z): p(z)
for f in glob.glob(S+'casca/res/*.xaml')+glob.glob(S+'config/res/*.xaml')+glob.glob(S+'instalador/res/*.xaml'):
    for m in re.finditer(r'(Text|Content|Title|ToolTip|AutomationProperties\.Name)="([^"{&]*)"',open(f).read()):
        if re.search('[A-Za-zÀ-ú]{2}',m[2]): p(m[2])
for l in open(S+'casca/res/paginas.txt'):
    x=l.rstrip('\n').split('|')
    if len(x)>3: p(x[1]); p(x[2]); p(x[3][len(x[1]):] if x[3].startswith(x[1]) else x[3])
open(sys.argv[1],'w').write('\n'.join(o))
print(len(o),sum(map(len,o)))
