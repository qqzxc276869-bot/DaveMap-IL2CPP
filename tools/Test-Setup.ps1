# Run in a fresh Windows PowerShell 5.1 process. The fixture is retained for inspection.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$SetupExe,
    [Parameter(Mandatory = $true)][string]$GamePath,
    [Parameter(Mandatory = $true)][string]$LoaderZip,
    [Parameter(Mandatory = $true)][string]$Scratch
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $GamePath).ProviderPath.TrimEnd('\')
$base = (Resolve-Path -LiteralPath $Scratch).ProviderPath
if (($base + '\').StartsWith($source + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Choose a scratch directory outside the game installation.'
}
$test = Join-Path $base ('DaveMapTest-' + [guid]::NewGuid().ToString('N'))
$game = Join-Path $test 'game copy'
$package = Join-Path $test 'package'
$bad = Join-Path $test 'bad package'
$loaderName = 'BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip'
$metadata = 'DaveTheDiver_Data\il2cpp_data\Metadata\global-metadata.dat'
$plugin = Join-Path $game 'BepInEx\plugins\DaveMap\DaveMap.IL2CPP.dll'
$proxy = Join-Path $game 'winhttp.dll'
$core = Join-Path $game 'BepInEx\core\BepInEx.Unity.IL2CPP.dll'

function Assert-SetupCondition([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}
function Test-SetupRejection([string]$Case, [scriptblock]$Action) {
    try { $null = & $Action } catch [System.Management.Automation.MethodInvocationException] {
        Write-Output "Rejected $Case ($($_.Exception.GetBaseException().Message))"
        return
    }
    throw "Expected rejection: $Case"
}
function Get-FixtureHash([string]$Path) {
    return (Get-FileHash -Algorithm SHA256 -LiteralPath $Path).Hash
}
function Add-FixtureMarker([string]$Path) {
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    [IO.File]::WriteAllText($Path, 'Fixture-' + [guid]::NewGuid().ToString('N'))
    $protected[$Path] = Get-FixtureHash $Path
}
function Assert-FixtureIntact {
    foreach ($path in $protected.Keys) {
        Assert-SetupCondition ((Get-FixtureHash $path) -eq $protected[$path]) "Changed or deleted: $path"
    }
}

$null = [Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath $SetupExe).ProviderPath)
Write-Output "Fixture retained at $test"
$protected = @{}
foreach ($dir in @($game, $package, $bad)) { $null = [IO.Directory]::CreateDirectory($dir) }
Copy-Item -LiteralPath $LoaderZip -Destination (Join-Path $package $loaderName)
[IO.File]::WriteAllText((Join-Path $bad $loaderName), 'Invalid archive')

Test-SetupRejection 'empty directory' { [DaveMapSetup.Engine]::Check($game) }
$mono = Join-Path $test 'mono'
Add-FixtureMarker (Join-Path $mono 'DaveTheDiver_Data\Managed\Assembly-CSharp.dll')
$null = [IO.Directory]::CreateDirectory((Join-Path $mono 'MonoBleedingEdge'))
foreach ($name in @('DaveTheDiver.exe', 'UnityPlayer.dll', 'GameAssembly.dll', $metadata)) {
    $file = Join-Path $game $name
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
    Copy-Item -LiteralPath (Join-Path $source $name) -Destination $file
    $protected[$file] = Get-FixtureHash $file
    if ($name -in @('DaveTheDiver.exe', 'UnityPlayer.dll')) { Copy-Item -LiteralPath $file -Destination $mono }
}
Test-SetupRejection 'Mono' { [DaveMapSetup.Engine]::Check($mono) }
Write-Output ([DaveMapSetup.Engine]::Check($game))
Add-FixtureMarker (Join-Path $game 'SteamData\Save\Slot1.sav')
Test-SetupRejection 'bad loader ZIP' { [DaveMapSetup.Engine]::Install($game, $bad, $null) }
foreach ($file in @($proxy, $core, $plugin)) {
    Assert-SetupCondition (!(Test-Path -LiteralPath $file)) "Partial install after invalid archive: $file"
}
[IO.File]::WriteAllText($proxy, 'Conflicting proxy')
Test-SetupRejection 'existing winhttp.dll' { [DaveMapSetup.Engine]::Install($game, $package, $null) }
Assert-SetupCondition ([IO.File]::ReadAllText($proxy) -eq 'Conflicting proxy') 'Overwrote existing winhttp.dll'
Assert-SetupCondition (!(Test-Path -LiteralPath $plugin)) 'Installed despite proxy conflict'
Move-Item -LiteralPath $proxy -Destination (Join-Path $test 'conflicting-winhttp.dll')
Assert-FixtureIntact

[DaveMapSetup.Engine]::Install($game, $package, $null)
foreach ($file in @($proxy, $core, (Join-Path $game 'doorstop_config.ini'))) {
    $protected[$file] = Get-FixtureHash $file
}
$pluginHash = Get-FixtureHash $plugin
Add-FixtureMarker (Join-Path $game 'BepInEx\config\com.davediver.maponly.cfg')
Add-FixtureMarker (Join-Path $game 'BepInEx\plugins\OtherMod\OtherMod.dll')
[DaveMapSetup.Engine]::Install($game, $package, $null)
Assert-SetupCondition ((Get-FixtureHash $plugin) -eq $pluginHash) 'Reinstall changed the plugin'
Assert-FixtureIntact
Write-Output 'Fresh installation and loader reuse passed.'

$original = [IO.File]::ReadAllBytes($plugin)
[IO.File]::AppendAllText($plugin, 'Altered by regression test')
$modified = Get-FixtureHash $plugin
foreach ($action in @('Install', 'Uninstall')) {
    try {
        if ($action -eq 'Install') { [DaveMapSetup.Engine]::Install($game, $package, $null) }
        else { [DaveMapSetup.Engine]::Uninstall($game) }
    } catch [System.Management.Automation.MethodInvocationException] {
        Write-Output "$action refused the altered plugin ($($_.Exception.GetBaseException().Message))"
    }
    Assert-SetupCondition ((Get-FixtureHash $plugin) -eq $modified) "$action replaced or deleted a modified DLL"
    Assert-FixtureIntact
}
[IO.File]::WriteAllBytes($plugin, $original)
[DaveMapSetup.Engine]::Uninstall($game)
Assert-SetupCondition (!(Test-Path -LiteralPath $plugin)) 'Plugin still present after uninstall'
Assert-FixtureIntact
Write-Output 'PASS: setup, rejection, modified-file protection and uninstall checks.'
