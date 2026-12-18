# Compile against the local IL2CPP loader and the interop files it generated.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$GamePath,
    [string]$Project,
    [string]$Output
)
$ErrorActionPreference = 'Stop'
if (!$Project) { $Project = "$PSScriptRoot\..\src\Map" }
if (!$Output) { $Output = "$PSScriptRoot\..\build\DaveMap.IL2CPP.dll" }
$game = (Resolve-Path -LiteralPath $GamePath).ProviderPath
$src = (Resolve-Path -LiteralPath $Project).ProviderPath
$dll = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ([IO.Path]::GetExtension($dll) -ne '.dll') { throw 'Output must be a DLL filename.' }

$dotnet = (Get-Command dotnet -CommandType Application).Source
$compiler = & $dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^((\d+)\.\S+) \[(.+)\]$' -and [int]$Matches[2] -ge 6) {
        Join-Path $Matches[3] "$($Matches[1])\Roslyn\bincore\csc.dll"
    }
} | Select-Object -Last 1
if (!$compiler) { throw 'Install a .NET SDK (6 or later), then retry.' }

$options = @('-nologo','-nostdlib+','-target:library','-langversion:latest','-warn:4','-unsafe','-optimize+','-deterministic','-utf8output')
$options += '-out:"' + $dll + '"'
$references = [ordered]@{
    'dotnet' = 'System.Private.CoreLib System.Runtime System.Collections netstandard mscorlib'
    'BepInEx\core' = 'BepInEx.Core BepInEx.Unity.IL2CPP 0Harmony Il2CppInterop.Runtime'
    'BepInEx\interop' = 'Assembly-CSharp Assembly-CSharp-firstpass Il2Cppmscorlib Sirenix.Serialization UniRx UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.Physics2DModule UnityEngine.TextRenderingModule UnityEngine.ImageConversionModule UnityEngine.InputLegacyModule'
}
foreach ($folder in $references.Keys) {
    foreach ($name in $references[$folder].Split(' ')) {
        $file = Join-Path $game "$folder\$name.dll"
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) {
            throw "Missing $file. Check the game path and run BepInEx 6 IL2CPP once to generate interop files."
        }
        $options += '-r:"' + $file + '"'
    }
}
$images = 'MapFrame.frame MapFrame.warning MapIcons.catchnet MapIcons.chest MapIcons.escape MapIcons.oxygen MapIcons.player MapIcons.regionentrance MapIcons.seasoning MapIcons.weapon'
foreach ($image in $images.Split(' ')) {
    $options += '-resource:"' + (Join-Path $src "$image.png") + '",' + $image + '.png'
}
foreach ($file in Get-ChildItem -LiteralPath $src -Recurse -File -Filter '*.cs' | Sort-Object DirectoryName, Name) {
    if ($file.FullName.Substring($src.Length) -notmatch '[\\/](bin|obj)[\\/]') { $options += '"' + $file.FullName + '"' }
}

# A response file avoids Windows command-line length limits.
$dir = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dll))
$rsp = Join-Path $dir.FullName ([IO.Path]::GetRandomFileName())
try {
    [IO.File]::WriteAllLines($rsp, [string[]]$options, [Text.Encoding]::UTF8)
    & $dotnet $compiler -noconfig "@$rsp"
    if ($LASTEXITCODE -ne 0) { throw "Compiler exited with code $LASTEXITCODE." }
    Write-Output "Built $dll"
} finally {
    if (Test-Path -LiteralPath $rsp) { Remove-Item -LiteralPath $rsp }
}
