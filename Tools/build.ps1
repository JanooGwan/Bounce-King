param([switch]$Art,[switch]$ProfileFrames)
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    New-Item -ItemType Directory -Force Builds | Out-Null
    $compiler="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    function Build-Target {
        & $compiler /nologo /codepage:65001 /optimize+ @args
        if ($LASTEXITCODE) { throw "Compilation failed" }
    }
    if ($Art) {
        Build-Target /out:Builds\Art.exe Tools\Art.cs Tools\Materials.cs
        & .\Builds\Art.exe
        if ($LASTEXITCODE) { throw "Atlas generation failed" }
    }
    $core=Get-ChildItem Assets\Sky\*.cs -Exclude SkyCampaign.cs,UnityTemple.cs | Select-Object -ExpandProperty FullName
    Build-Target /out:Builds\Check.exe Tools\Check.cs Tools\Pilot.cs @core
    & .\Builds\Check.exe
    if ($LASTEXITCODE) { throw "Gameplay checks failed" }

    $desktop=@('Tools\Desktop.cs','/resource:Assets\Resources\Sky\Art.png,Art',
        'Tools\FrameClock.cs','Tools\TempleRaster.cs',
        '/resource:Assets\Resources\Sky\TempleSkies.png,TempleSkies',
        '/resource:Assets\Resources\Sky\TempleDusk.png,TempleDusk',
        '/resource:Assets\Resources\Sky\Relics.png,Relics',
        '/resource:Assets\Resources\Sky\ArtIndex.txt,Index') + $core
    Build-Target /out:Builds\Smoke.exe /main:Smoke Tools\Smoke.cs Tools\Pilot.cs @desktop
    & .\Builds\Smoke.exe
    if ($LASTEXITCODE) { throw "Render checks failed" }
    Build-Target /target:winexe /out:Builds\BounceKing.exe @desktop
    Write-Output 'Built Builds\BounceKing.exe'
    if ($ProfileFrames) {
        Build-Target /out:Builds\Profile.exe /main:Profile Tools\Profile.cs Tools\Pilot.cs @desktop
        & .\Builds\Profile.exe
        if ($LASTEXITCODE) { throw "Frame measurement failed" }
    }
} finally { Pop-Location }
