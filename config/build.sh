#!/bin/bash
set -e
cd "$(dirname "$0")"
mkdir -p build
W=${WPF_GAC:-/tmp/wp3/drive_c/windows/mono/mono-2.0/lib/mono/gac}
R=""; for a in PresentationFramework PresentationCore WindowsBase System.Xaml; do R="$R -r:$(find $W/$a -name $a.dll | head -1)"; done

cat > build/app.rc <<X
1 ICON "res/icone.ico"
1 24 "res/app.manifest"
1 VERSIONINFO
FILEVERSION 2,7,0,0
PRODUCTVERSION 2,7,0,0
BEGIN
 BLOCK "StringFileInfo" BEGIN BLOCK "041604B0" BEGIN
  VALUE "FileDescription", "KShell UI Settings"
  VALUE "ProductName", "KShell UI"
  VALUE "FileVersion", "2.7.0"
  VALUE "ProductVersion", "2.7.0"
 END END
 BLOCK "VarFileInfo" BEGIN VALUE "Translation", 0x416, 1200 END
END
X
x86_64-w64-mingw32-windres --use-temp-file --preprocessor=cat -O res -i build/app.rc -o build/app.res

python3 ../idiomas/marcar.py build/src src/*.cs 
mcs -sdk:4.7.2-api -target:winexe -optimize+ -langversion:7 $D \
  $R -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Management.dll -r:Microsoft.CSharp.dll \
  -win32res:build/app.res -resource:build/src/textos.gz,textos.gz -resource:res/Janela.xaml,Janela.xaml -resource:res/Tema.xaml,Tema.xaml -resource:res/Icones.xaml,Icones.xaml -resource:res/icone.png,icone.png \
  -out:build/${O:-Configuracoes}.exe build/src/*.cs
ls -la build/${O:-Configuracoes}.exe
