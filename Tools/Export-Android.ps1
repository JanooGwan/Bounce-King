[CmdletBinding()]
param(
    [switch]$LiveAds,
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.16f1\Editor\Unity.exe',
    [string]$OutputRoot = $env:TEMP
)
$ErrorActionPreference='Stop'
$root = Split-Path $PSScriptRoot -Parent
$demo = @{
    app='ca-app-pub-3940256099942544~3347511713'
    reward='ca-app-pub-3940256099942544/5224354917'
    interstitial='ca-app-pub-3940256099942544/1033173712'
}
$profile='TestAds'
$ids=$demo
if ($LiveAds) {
    $profile='LiveAds'
    $ids=Get-Content -LiteralPath "$root/AdMob.local.json" -Raw | ConvertFrom-Json
    if ($ids.app -isnot [string] -or $ids.app -cnotmatch '\A(ca-app-pub-[0-9]{16})~[0-9]{10}\z') {
        throw 'Invalid Android AdMob app ID'
    }
    $publisher=$Matches[1]
    if ($publisher -eq 'ca-app-pub-3940256099942544' -or $ids.reward -eq $ids.interstitial) {
        throw 'Live ads require a non-demo publisher and two distinct units'
    }
    foreach ($unit in @($ids.reward,$ids.interstitial)) {
        if ($unit -isnot [string] -or $unit -cnotmatch ("\A"+$publisher+"/[0-9]{10}\z")) {
            throw 'Both ad units must belong to the app publisher'
        }
    }
}

# Unity and the mobile ads plugin update files on disk during export. Never reuse
# a project between modes, even after a failed build or interrupted Unity process.
$out=Join-Path $OutputRoot ("GoodBounce-$profile-"+[guid]::NewGuid().ToString('N').Substring(0,8))
$project="$out/Game"
foreach ($folder in 'Packages','Assets/Editor','Assets/Plugins','Assets/Scenes','Assets/Resources') {
    New-Item -ItemType Directory -Path "$project/$folder" -Force | Out-Null
}
foreach ($path in 'ProjectSettings','Assets/Sky','Assets/Resources/Sky','Assets/Plugins/Android',
                  'Assets/ExternalDependencyManager','Assets/GoogleMobileAds',
                  'Assets/Scenes/SkyCampaign.unity','Assets/Scenes/SkyCampaign.unity.meta') {
    Copy-Item -LiteralPath "$root/$path" -Destination "$project/$path" -Recurse
}
Copy-Item -LiteralPath "$PSScriptRoot/ExportAndroid.cs" -Destination "$project/Assets/Editor"
$modules='audio','imageconversion','androidjni','unityanalytics'
$deps=@{}
foreach ($name in $modules) { $deps["com.unity.modules.$name"]='1.0.0' }
[IO.File]::WriteAllText("$project/Packages/manifest.json",(@{dependencies=$deps} | ConvertTo-Json))

function Set-StagedAdId([string]$file,[string]$sample,[string]$value) {
    $content=[IO.File]::ReadAllText($file)
    if ([regex]::Matches($content,[regex]::Escape($sample)).Count -ne 1) {
        throw "Expected a unique demo ID in $file"
    }
    if ($LiveAds) { [IO.File]::WriteAllText($file,$content.Replace($sample,$value)) }
}
$settings="$project/Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"
$adapter="$project/Assets/Sky/AndroidAds.cs"
Set-StagedAdId $settings $demo.app $ids.app
Set-StagedAdId $adapter $demo.reward $ids.reward
Set-StagedAdId $adapter $demo.interstitial $ids.interstitial

Write-Output "Exporting $profile to $out"
$log="$out/Unity.log"
$job=Start-Process -FilePath $Unity -ArgumentList @('-batchmode','-quit','-nographics',
    '-buildTarget','Android','-projectPath',('"{0}"' -f $project),'-executeMethod',
    'ExportAndroid.Run','-logFile',('"{0}"' -f $log)) -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0) { throw "Unity export failed. See $log" }
$library="$out/Gradle/unityLibrary"
[xml]$xml=Get-Content -LiteralPath "$library/GoogleMobileAdsPlugin.androidlib/AndroidManifest.xml" -Raw
$meta=$xml.manifest.application.'meta-data' | Where-Object { $_.name -eq 'com.google.android.gms.ads.APPLICATION_ID' }
if (@($meta).Count -ne 1 -or $meta.value -cne $ids.app) { throw 'Exported Android app ID mismatch' }
$metadata=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes(
    "$library/src/main/assets/bin/Data/Managed/Metadata/global-metadata.dat"))
$units=[regex]::Matches($metadata,'ca-app-pub-[0-9]{16}/[0-9]{10}') |
    ForEach-Object { $_.Value } | Sort-Object -Unique
if (@($units).Count -ne 2 -or $units -cnotcontains $ids.reward -or $units -cnotcontains $ids.interstitial) {
    throw 'Unexpected ad units in IL2CPP metadata'
}
Write-Output "Verified $profile app ID and both units in $out/Gradle"
