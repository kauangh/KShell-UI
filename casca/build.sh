#!/bin/bash
set -e
cd "$(dirname "$0")"; mkdir -p build
W=${WPF_GAC:-/tmp/wp3/drive_c/windows/mono/mono-2.0/lib/mono/gac}
R=""; for a in PresentationFramework PresentationCore WindowsBase System.Xaml; do R="$R -r:$(find $W/$a -name $a.dll | head -1)"; done
cat > build/app.rc <<X
1 ICON "res/icone.ico"
1 24 "res/app.manifest"
1 VERSIONINFO
FILEVERSION 3,1,5,0
PRODUCTVERSION 3,1,5,0
BEGIN
 BLOCK "StringFileInfo" BEGIN BLOCK "041604B0" BEGIN
  VALUE "FileDescription", "KShell UI"
  VALUE "ProductName", "KShell UI"
  VALUE "FileVersion", "3.1.5"
  VALUE "ProductVersion", "3.1.5"
 END END
 BLOCK "VarFileInfo" BEGIN VALUE "Translation", 0x416, 1200 END
END
X
x86_64-w64-mingw32-windres --use-temp-file --preprocessor=cat -O res -i build/app.rc -o build/app.res
C=../config/src
for x in "x86_64 64" "i686 32"; do set -- $x
sed "s/1 ICON.*//; s/1 24 .*//; s/\"KShell UI\"/\"KShell UI file dialog\"/" build/app.rc > build/d$2.rc; $1-w64-mingw32-windres --use-temp-file --preprocessor=cat -O coff -i build/d$2.rc -o build/d$2.o
$1-w64-mingw32-g++ -O2 -shared -static -s -fno-exceptions -fno-rtti dialogo/dialogo.cpp dialogo/dialogo.def build/d$2.o -Wl,--kill-at -o build/Dialogo$2.dll -lole32 -luuid -lshlwapi -lshell32 -luser32; done
python3 ../idiomas/marcar.py build/src src/*.cs ../config/src/Wifi.cs ../config/src/Bt.cs ../config/src/Audio.cs ../config/src/Tela.cs ../config/src/Casca.cs ../config/src/Textos.cs ../config/src/Elevar.cs ../config/src/Lugar.cs ../config/src/Versao.cs ../config/src/Core.cs
mcs -sdk:4.7.2-api -target:winexe -optimize+ -langversion:7 -nowarn:0649,0169,0414,0219,0168 $D $R -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Management.dll -r:System.Data.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll -r:Microsoft.CSharp.dll \
 -win32res:build/app.res -resource:build/src/textos.gz,textos.gz -resource:res/Tema.xaml,Tema.xaml -resource:res/Tema2.xaml,Tema2.xaml -resource:res/Lista.xaml,Lista.xaml -resource:res/Arquivos.xaml,Arquivos.xaml -resource:res/arquivos.png,arquivos.png -resource:res/paginas.txt,paginas.txt -resource:../config/build/Configuracoes.exe,Configuracoes.exe \
 -out:build/${O:-Interface}.exe build/src/*.cs
ls -la build/${O:-Interface}.exe
