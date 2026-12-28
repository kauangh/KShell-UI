import re,glob,collections
def lits(s):
    out=[];i=0;n=len(s)
    while i<n:
        c=s[i]
        if s.startswith('//',i): i=s.find('\n',i); i=n if i<0 else i; continue
        if s.startswith('/*',i): i=s.find('*/',i)+2; continue
        if c=="'":
            m=re.match(r"'(\\.[^']*|[^'\\])'",s[i:]); i+=m.end() if m else 1; continue
        if s.startswith('@"',i):
            j=i+2;b=''
            while True:
                k=s.index('"',j)
                if s[k:k+2]=='""': b+=s[j:k]+'"'; j=k+2; continue
                b+=s[j:k]; break
            out.append((i,k+1,b,True)); i=k+1; continue
        if c=='"':
            j=i+1
            while s[j]!='"': j+=2 if s[j]=='\\' else 1
            out.append((i,j+1,s[i+1:j],False)); i=j+1; continue
        i+=1
    return out
