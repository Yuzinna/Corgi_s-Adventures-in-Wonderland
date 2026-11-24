# Compile-checks the runtime scripts of this repo with the Roslyn that ships with the Unity editor.
# Use it when you edit code in a git worktree: the Unity editor opened on the main checkout does not
# compile worktree changes, so this is the quickest way to catch compile errors.
#
# Usage (from anywhere):  powershell -NoProfile -File Tools\compile_check.ps1
# Output ends with "exit=0" when everything compiles. This only checks that the code compiles; it does
# not run the game. Editor-only scripts are skipped except SlimeCompanionSetup.cs.
#
# How it works: Corgi.Core (asmdef) is compiled first, then every other runtime script is compiled
# against it, the Unity engine modules and the package assemblies in the MAIN checkout's
# Library\ScriptAssemblies (so the main checkout must have been opened in Unity at least once).
# NOTE: keep this file ASCII-only. Windows PowerShell 5.1 reads BOM-less files as ANSI and garbles
# non-ASCII comments, which can swallow the code on the same line.

$ErrorActionPreference = 'Stop'

# --- locate things -------------------------------------------------------------------------------
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$main = $repo
if ($repo -match '\\\.claude\\worktrees\\') { $main = $repo -replace '\\\.claude\\worktrees\\.*$', '' }

$unityExe = $null
$proc = Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.Path } | Select-Object -First 1
if ($proc) { $unityExe = $proc.Path }
if (-not $unityExe) { $unityExe = 'C:\Program Files\Unity\Hub\Editor\6000.2.6f2\Editor\Unity.exe' }
$data = Join-Path (Split-Path $unityExe) 'Data'
$dotnet = Join-Path $data 'NetCoreRuntime\dotnet.exe'
$csc = Join-Path $data 'DotNetSdkRoslyn\csc.dll'

$sa = Join-Path $main 'Library\ScriptAssemblies'
if (-not (Test-Path $sa)) { $sa = Join-Path $repo 'Library\ScriptAssemblies' }
foreach ($p in @($dotnet, $csc, $sa)) { if (-not (Test-Path $p)) { throw "not found: $p" } }

$tmp = Join-Path $env:TEMP 'corgi_compile_check'
New-Item -ItemType Directory -Force $tmp | Out-Null

# --- references ----------------------------------------------------------------------------------
$engineRefs = @(Join-Path $data 'NetStandard\ref\2.1.0\netstandard.dll')
$engineRefs += Get-ChildItem (Join-Path $data 'Managed\UnityEngine') -Filter *.dll | ForEach-Object { $_.FullName }

# --- 1) Corgi.Core ------------------------------------------------------------------------------
$coreSrc = @(Get-ChildItem (Join-Path $repo 'Assets\01_Scripts\Core') -Recurse -Filter *.cs | ForEach-Object { $_.FullName })
$coreOut = Join-Path $tmp 'core.dll'
$coreArgs = @($csc, '/target:library', '/langversion:9', '/nostdlib', '/noconfig', '/nologo', '/nullable-', '/warn:0', "/out:$coreOut") + ($engineRefs | ForEach-Object { "/r:$_" }) + $coreSrc
& $dotnet @coreArgs
"core exit=$LASTEXITCODE (sources: $($coreSrc.Count))"
if ($LASTEXITCODE -ne 0) { exit 1 }

# --- 2) everything else (Assembly-CSharp equivalent) ---------------------------------------------
$refs = $engineRefs + @($coreOut)
$packages = 'Assembly-CSharp', 'Unity.InputSystem', 'Unity.Cinemachine', 'Unity.TextMeshPro', 'UnityEngine.UI',
            'Unity.RenderPipelines.Universal.Runtime', 'Unity.RenderPipelines.Universal.2D.Runtime', 'Unity.RenderPipelines.Core.Runtime', 'Unity.Mathematics',
            'Unity.Collections', 'Unity.2D.Common.Runtime', 'Unity.2D.Animation.Runtime', 'Unity.2D.Tilemap.Extras', 'Unity.Timeline'
foreach ($n in $packages) { $refs += (Join-Path $sa "$n.dll") }

$skip = '\\Editor\\|\\ThirdParty\\|\\Plugins\\|\\TextMesh Pro\\|\\TeamThirdparty\\|\\01_Scripts\\Core\\|\\Tests\\'
$src = @(Get-ChildItem (Join-Path $repo 'Assets') -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch $skip } | ForEach-Object { $_.FullName })
$setup = Join-Path $repo 'Assets\01_Scripts\Editor\SlimeCompanionSetup.cs'
if (Test-Path $setup) { $src += $setup }
"runtime sources: $($src.Count)"

$out = Join-Path $tmp 'check.dll'
$args2 = @($csc, '/target:library', '/langversion:9', '/nostdlib', '/noconfig', '/nologo', '/nullable-', '/warn:0', '/define:UNITY_2022_1_OR_NEWER;UNITY_EDITOR', "/out:$out") + ($refs | ForEach-Object { "/r:$_" }) + $src
& $dotnet @args2
"exit=$LASTEXITCODE"
exit $LASTEXITCODE
