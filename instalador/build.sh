#!/bin/bash
# Compila tudo e gera os dois instaladores: KShell-UI-Setup.exe e Universal-Store-Setup.exe
# D=-define:TESTE compila com dados de exemplo, para rodar no Wine.
set -e
cd "$(dirname "$0")"; mkdir -p build
(cd ../config && D="$D" O=Configuracoes ./build.sh); (cd ../casca && D="$D" O=Interface ./build.sh); (cd ../unistore && D="$D" ./build.sh); (cd ../gerente && D="$D" ./build.sh)
../assinatura/assinar.sh ../config/build/Configuracoes.exe ../casca/build/Interface.exe ../gerente/build/KShellTaskmgr.exe ../unistore/build/UniversalStore.exe ../casca/build/Dialogo64.dll ../casca/build/Dialogo32.dll
W=${WPF_GAC:-/tmp/wp3/drive_c/windows/mono/mono-2.0/lib/mono/gac}
R=""; for a in PresentationFramework PresentationCore WindowsBase System.Xaml; do R="$R -r:$(find $W/$a -name $a.dll | head -1)"; done
python3 ../idiomas/marcar.py build/src src/*.cs ../casca/src/Ui.cs ../config/src/Core.cs ../config/src/Casca.cs ../config/src/Textos.cs ../config/src/Elevar.cs ../config/src/Lugar.cs
fazer() { # saída | nome | pasta do ícone | opções
  sed "s/\"FileDescription\", \"KShell UI\"/\"FileDescription\", \"$2 Setup\"/; s/\"ProductName\", \"KShell UI\"/\"ProductName\", \"$2\"/; s#res/icone.ico#$3/icone.ico#" ../casca/build/app.rc > build/app.rc
  x86_64-w64-mingw32-windres --use-temp-file --preprocessor=cat -O res -i build/app.rc -o build/app.res
  mcs -sdk:4.7.2-api -target:winexe -optimize+ -langversion:7 -nowarn:0649,0169,0414,0219,0168 $D $R -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Management.dll -r:Microsoft.CSharp.dll -win32res:build/app.res -resource:build/src/textos.gz,textos.gz \
   -resource:../casca/res/Tema.xaml,Tema.xaml -resource:res/Janela.xaml,Janela.xaml -resource:$3/icone.png,icone.png -resource:../unistore/build/UniversalStore.exe,UniversalStore.exe -resource:../unistore/res/catalogo.json,catalogo.json \
   -resource:../assinatura/cert.cer,cert.cer $4 -out:build/$1 build/src/*.cs
  ../assinatura/assinar.sh build/$1
}
fazer KShell-UI-Setup.exe "KShell UI" res "-resource:../casca/build/Interface.exe,Interface.exe -resource:../config/build/Configuracoes.exe,Configuracoes.exe -resource:../gerente/build/KShellTaskmgr.exe,KShellTaskmgr.exe -resource:../casca/build/Dialogo64.dll,Dialogo64.dll -resource:../casca/build/Dialogo32.dll,Dialogo32.dll"
fazer Universal-Store-Setup.exe "Universal Store" ../unistore/res "-define:SOLOJA"
ls -la build/*.exe
