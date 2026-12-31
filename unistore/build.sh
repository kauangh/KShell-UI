#!/bin/bash
set -e
cd "$(dirname "$0")"; mkdir -p build
W=${WPF_GAC:-/tmp/wp3/drive_c/windows/mono/mono-2.0/lib/mono/gac}
R=""; for a in PresentationFramework PresentationCore WindowsBase System.Xaml; do R="$R -r:$(find $W/$a -name $a.dll | head -1)"; done
recurso() { # nome descricao
cat > build/$1.rc <<X
1 ICON "res/icone.ico"
1 24 "res/app.manifest"
1 VERSIONINFO
FILEVERSION 3,1,4,0
PRODUCTVERSION 3,1,4,0
BEGIN
 BLOCK "StringFileInfo" BEGIN BLOCK "041604B0" BEGIN
  VALUE "FileDescription", "$2"
  VALUE "ProductName", "Universal Store"
  VALUE "FileVersion", "3.1.4"
  VALUE "ProductVersion", "3.1.4"
 END END
 BLOCK "VarFileInfo" BEGIN VALUE "Translation", 0x416, 1200 END
END
X
x86_64-w64-mingw32-windres --use-temp-file --preprocessor=cat -O res -i build/$1.rc -o build/$1.res; }
S=""; for f in scripts/*.ps1; do S="$S -resource:$f,scripts.$(basename $f)"; done
for f in idiomas/*.txt; do S="$S -resource:$f,idiomas.$(basename $f)"; done
C="-sdk:4.7.2-api -target:winexe -optimize+ -langversion:7 $D $R -r:System.Web.Extensions.dll -r:System.Xml.dll -r:System.Core.dll $S -resource:res/Tema.xaml,Tema.xaml -resource:res/Icones.xaml,Icones.xaml -resource:res/icone.png,icone.png src/Core.cs src/Gerenciadores.cs src/Ui.cs src/Textos.cs src/Info.cs ../config/src/Elevar.cs ../config/src/Lugar.cs ../config/src/Escolher.cs"
recurso UniversalStore "Universal Store"
mcs $C -win32res:build/UniversalStore.res -out:build/UniversalStore.exe -resource:res/Janela.xaml,Janela.xaml -resource:res/catalogo.json,catalogo.json src/App.cs
ls -la build/UniversalStore.exe
