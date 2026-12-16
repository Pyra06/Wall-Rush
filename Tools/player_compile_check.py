"""Create a 'player build' simulation csproj (no UNITY_EDITOR define, no UnityEditor refs) and build it.
Usage: python player_compile_check.py  (run from project root)"""
import re, subprocess, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src = open(os.path.join(ROOT, "Assembly-CSharp.csproj"), encoding="utf-8").read()
# drop UnityEditor references
src = re.sub(r'<Reference Include="UnityEditor[^"]*">.*?</Reference>\s*', '', src, flags=re.S)
# drop project references to *.Editor projects
src = re.sub(r'<ProjectReference Include="[^"]*Editor[^"]*">.*?</ProjectReference>\s*', '', src, flags=re.S)
# drop editor defines
src = re.sub(r'UNITY_EDITOR(_64|_WIN)?;', '', src)
if "--ios" in sys.argv:
    src = src.replace('PLATFORM_ANDROID;UNITY_ANDROID;UNITY_ANDROID_API;', 'PLATFORM_IOS;UNITY_IOS;UNITY_IPHONE;UNITY_IPHONE_API;')
src = src.replace('<AssemblyName>Assembly-CSharp</AssemblyName>', '<AssemblyName>PlayerSimCheck</AssemblyName>')
src = src.replace('<OutputPath>Temp\\bin\\Debug\\</OutputPath>', '<OutputPath>Temp\\playersim\\bin\\</OutputPath>')
src = src.replace('<BaseIntermediateOutputPath>Temp\\obj\\$(MSBuildProjectName)</BaseIntermediateOutputPath>', '<BaseIntermediateOutputPath>Temp\\playersim\\obj\\</BaseIntermediateOutputPath>')
out = os.path.join(ROOT, "_PlayerSimCheck.csproj")
open(out, "w", encoding="utf-8").write(src)
try:
    r = subprocess.run(["dotnet", "build", out, "-nologo", "-v:q", "-clp:NoSummary"], cwd=ROOT, capture_output=True, text=True)
    lines = [l for l in (r.stdout + r.stderr).splitlines() if ("Assets\\Scripts" in l) or " error " in l or "Error(s)" in l]
    seen = set()
    for l in lines:
        if l not in seen:
            seen.add(l); print(l)
    print("EXIT", r.returncode)
finally:
    os.remove(out)
