param(
    [Parameter(Mandatory)][string]$GameRoot,
    [ValidateSet('Koikatu','KoikatsuSunshine','CharaStudio')][string]$Player,
    [ValidateSet('KK','KKS')][string]$Game = 'KK'
)
$ErrorActionPreference = 'Stop'
$Game = $Game.ToUpperInvariant()
$main = if ($Game -eq 'KKS') { 'KoikatsuSunshine' } else { 'Koikatu' }
if (!$Player) { $Player = $main }
if ($Player -notin $main,'CharaStudio') { throw "Invalid player for $Game" }
$lib = Join-Path $GameRoot "$($Player)_Data/Managed"
$modules = @('mscorlib','System','System.Core','UnityEngine','Assembly-CSharp')
$framework = 'v3.5'
if ($Game -eq 'KKS') {
    $framework = 'v4.0.30319'
    $modules += 'UnityEngine.CoreModule'
}
if (!(Test-Path -LiteralPath "$lib/mscorlib.dll") -or
    ((Test-Path -LiteralPath "$lib/UnityEngine.CoreModule.dll") -ne ($Game -eq 'KKS'))) {
    throw "Invalid Managed directory for $Game : $lib"
}
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework\$framework\csc.exe"
$outDir = Join-Path $PSScriptRoot "bin/$Game"
if ($Player -eq 'CharaStudio') { $outDir = Join-Path $outDir 'Studio' }
New-Item -Path $outDir -ItemType Directory -Force | Out-Null
$refs = $modules | ForEach-Object {"/r:$lib/$_.dll"}
$sources = @('HeadFrame.cs','TrackedHead.cs','FaceTrackingPlugin.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $compiler /nologo /noconfig /nostdlib /target:library /optimize+ /warn:4 /warnaserror+ "/define:$Game" "/out:$outDir\KKLT.FaceTracking.dll" $refs "/r:$GameRoot/BepInEx/core/BepInEx.dll" $sources
if ($LASTEXITCODE -ne 0) {throw "Compile failed for $Player"}
Get-FileHash -LiteralPath "$outDir/KKLT.FaceTracking.dll" | Format-List Hash
