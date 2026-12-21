param([switch]$Tests,[switch]$Preview,[string]$OutputDir='dist')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sdk=(dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install .NET SDK 8 or later.' }
$compiler=Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$null=New-Item -ItemType Directory -Force $OutputDir
$refs='mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Security' | ForEach-Object { "/reference:$fx\$_.dll" }
$common=@('/nologo','/nostdlib+','/noconfig','/langversion:10','/platform:x64','/deterministic','/optimize+','/utf8output','/resource:app/profile.txt,profile','app/Archive.cs','app/Engine.cs')
if ($Tests) {
    dotnet $compiler @refs @common /target:exe "/out:$OutputDir/Tests.exe" tests/Tests.cs
} else {
    $art=Get-ChildItem -File -LiteralPath app/Art -Filter '*.png' | Where-Object BaseName -ne 'ARM1A0' | Sort-Object Name | ForEach-Object {
        "/resource:$($_.FullName),$($_.BaseName)"
    }
    $target=if($Preview){ @('/target:exe',"/out:$OutputDir/LayoutTest.exe",'/main:Eternal.LayoutTest','tests/LayoutTest.cs') }
            else { @('/target:winexe',"/out:$OutputDir/EternalSpaceSaver.exe") }
    dotnet $compiler @refs @common @art @target /win32manifest:app/app.manifest /win32icon:app/optimizer.ico /resource:app/logo.png,logo app/Hud.cs app/Buttons.cs app/Window.cs
}
if ($LASTEXITCODE) { throw 'Compilation failed' }
