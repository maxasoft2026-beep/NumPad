# пробно копие: друга папка, други имена на знаците, без uiAccess - не пипа инсталираната NumPad
S="$(cd "$(dirname "$0")/.." && pwd)"; L="$TEMP/npw/lok"; W=$(cygpath -w "$L"); CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
rm -rf "$L"; mkdir -p "$L/inst" "$L/data"
mk(){ d="$L/src$1"; mkdir -p "$d"; cp "$S"/{NumPad.cs,Update.cs,NumPad.ico,NumPad.manifest,words_bg.gz,words_en.gz} "$d/"; python - "$d" "$1" "$W" "$2" <<'PY'
import sys,re
d,v,w,br=sys.argv[1:5]
p=d+'/NumPad.cs'; s=open(p,encoding='utf-8-sig',newline='').read()
s=s.replace('2.5.0.0',v+'.0').replace('InformationalVersion("2.5.0")','InformationalVersion("%s")'%v).replace('string Version = "2.5.0"','string Version = "%s"'%v)
a='return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"MaxaSoft\\NumPad");'; assert a in s; s=s.replace(a,'return @"%s\\inst";'%w)
a='return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NumPad");'; assert a in s; s=s.replace(a,'return @"%s\\data";'%w)
s=s.replace('NumPad_ozdravkov_','NumPadLOK_')
if br=='1': s=s.replace('        L.Lang = App.DefaultLang;','        Environment.Exit(3);\r\n        L.Lang = App.DefaultLang;',1)
open(p,'w',encoding='utf-8-sig',newline='').write(s)
p=d+'/Update.cs'; s=open(p,encoding='utf-8-sig',newline='').read().replace('Global\\MaxaSoft.NumPad.','Local\\LOK.NumPad.'); open(p,'w',encoding='utf-8-sig',newline='').write(s)
PY
( cd "$d" && MSYS_NO_PATHCONV=1 "$CSC" /nologo /target:winexe /codepage:65001 /win32icon:NumPad.ico /win32manifest:NumPad.manifest /resource:NumPad.ico,NumPad.ico /resource:words_bg.gz,words_bg.gz /resource:words_en.gz,words_en.gz /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /r:Microsoft.CSharp.dll "/out:$1.exe" NumPad.cs Update.cs | grep -E "error" ; mv $1.exe "$L/$1.exe" ); }
mk 2.5.0 0 & mk 2.5.1 0 & mk 2.5.2 1 & wait; ls "$L"/*.exe
