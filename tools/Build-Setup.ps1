[CmdletBinding()]
param([string]$Plugin)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..").ProviderPath
if (!$Plugin) { $Plugin = "$root\build\DaveMap.IL2CPP.dll" }
$out = [IO.Directory]::CreateDirectory("$root\build").FullName
$src = Join-Path $root 'src\Installer'
$exe = "$out\DaveMap-Setup-1.4.3.1-win-x64.exe"
# The game uses .NET 6 through BepInEx. The installer only needs Windows .NET Framework.
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$payload = (Resolve-Path -LiteralPath $Plugin).ProviderPath
$art = [IO.File]::ReadAllBytes("$root\src\Map\MapIcons.player.png")
$ico = Join-Path $out 'compass.ico'
$writer = [IO.BinaryWriter]::new([IO.File]::Create($ico))
try {
    $writer.Write([byte[]](0,0,1,0,1,0,96,96,0,0,1,0,32,0))
    $writer.Write([int]$art.Length)
    $writer.Write([int]22)
    $writer.Write($art)
} finally { $writer.Dispose() }
$opts = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',
    '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.IO.Compression.dll',
    "/resource:$payload,DaveMap.IL2CPP.dll","/resource:$root\LICENSE,DaveMap-LICENSE.txt",
    "/resource:$root\NOTICE.md,DaveMap-NOTICE.md","/win32manifest:$src\app.manifest",
    "/win32icon:$ico","/out:$exe","$src\Engine.cs","$src\Window.cs")
& $compiler @opts
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
Get-FileHash -LiteralPath $exe | Format-Table -AutoSize
