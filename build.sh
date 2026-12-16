#!/bin/sh
# Needs mono-mcs and the .NET Framework 4.5 reference libraries. On Windows, csc.exe takes the same options.
set -e
D=/usr/lib/mono/4.5-api
R="-nostdlib -noconfig"; for a in mscorlib System System.Core System.Windows.Forms System.Drawing System.IO.Compression System.IO.Compression.FileSystem; do R="$R -r:$D/$a.dll"; done
S=""; for f in art/*.png art/*.jpg art/*.ico art/*.ttf; do S="$S -res:$f,$(basename $f)"; done
mcs $R $S -target:winexe -platform:anycpu -optimize+ -win32icon:art/menu.ico -out:"Zero Hour Mod Menu.exe" ZeroHourModMenu.cs
mcs $R $S -main:Test -out:test.exe ZeroHourModMenu.cs Test.cs
