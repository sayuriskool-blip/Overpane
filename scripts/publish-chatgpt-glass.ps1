<#
.SYNOPSIS
  Builds the ChatGPT Glass special build into a self-contained folder you can run from anywhere.

.DESCRIPTION
  Publishes src/Overpane.App (Release, win-x64, self-contained) to -Destination. The folder needs no installed .NET.
  Your settings and ChatGPT sign-in live in %APPDATA%\OverpaneChatGlass and %LOCALAPPDATA%\OverpaneChatGlass, so
  re-running this script to update keeps them. Run it from Windows PowerShell or pwsh:

    powershell -ExecutionPolicy Bypass -File scripts\publish-chatgpt-glass.ps1
    powershell -ExecutionPolicy Bypass -File scripts\publish-chatgpt-glass.ps1 -StartMenuShortcut

  See docs/special/chatgpt-glass.md.

.PARAMETER Destination
  Output folder. Default: %LOCALAPPDATA%\Programs\ChatGPT Glass

.PARAMETER StartMenuShortcut
  Also create (or refresh) a "ChatGPT Glass" shortcut in your Start menu.
#>
param(
    [string] $Destination = (Join-Path $env:LOCALAPPDATA 'Programs\ChatGPT Glass'),
    [switch] $StartMenuShortcut
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repo 'src\Overpane.App\Overpane.App.csproj'
$exe = Join-Path $Destination 'Overpane.exe'

# The SDK may be a per-user install (as on the development PC) rather than on PATH.
$dotnet = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'
if (Test-Path $dotnet) {
    $env:DOTNET_ROOT = Split-Path -Parent $dotnet
} else {
    $dotnet = 'dotnet'
}

# Files in use cannot be replaced: ask for a clean exit instead of killing it (a kill skips saving the window state).
$running = Get-Process -Name Overpane -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
if ($running) {
    throw "ChatGPT Glass is running from $Destination. Exit it from its tray menu, then run this script again."
}

Write-Host "Publishing ChatGPT Glass to $Destination ..."
& $dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=false -o $Destination --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

if ($StartMenuShortcut) {
    $programs = [Environment]::GetFolderPath('Programs')
    $link = Join-Path $programs 'ChatGPT Glass.lnk'
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = $exe
    $shortcut.WorkingDirectory = $Destination
    $shortcut.Description = 'ChatGPT with a see-through background'
    $shortcut.Save()
    Write-Host "Start menu shortcut: $link"
}

Write-Host ''
Write-Host "Done. Start it with:"
Write-Host "  & `"$exe`""
