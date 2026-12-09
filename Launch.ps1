param([string]$Godot)

$ErrorActionPreference = 'Stop'
if (-not $Godot) {
    $Godot = $env:GODOT_DOTNET
}
if (-not $Godot) {
    $command = Get-Command godot-mono, Godot_v4.6.3-stable_mono_win64_console.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if ($command) { $Godot = $command.Source }
}
if (-not $Godot) {
    throw 'Set GODOT_DOTNET or pass -Godot with the path to Godot 4.6.3 .NET.'
}
$Godot = (Get-Command $Godot -ErrorAction Stop).Source
$engineVersion = & $Godot --version
if ($engineVersion -notmatch '^4\.6\.3\..*\.mono\.') {
    throw "Godot 4.6.3 .NET is required. Found: $engineVersion"
}
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build TalaRoverEdition.csproj --nologo
    if ($LASTEXITCODE -ne 0) { throw 'C# build failed.' }
    & $Godot --headless --path . --import
    if ($LASTEXITCODE -ne 0) { throw 'Godot import failed.' }
    & $Godot --path .
} finally {
    Pop-Location
}
