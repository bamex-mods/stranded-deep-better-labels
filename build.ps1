[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$GameRoot)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GameRoot).Path
$managed=Join-Path $game 'Stranded_Deep_Data\Managed'
$core=Join-Path $game 'BepInEx\core'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$refs=@('Assembly-CSharp.dll','Assembly-CSharp-firstpass.dll','Rewired_Core.dll','bolt.dll','bolt.user.dll' | ForEach-Object {Join-Path $managed $_})
$refs+=@('BepInEx.dll','0Harmony.dll' | ForEach-Object {Join-Path $core $_})
$refs+=@(Get-ChildItem -LiteralPath $managed -File -Filter 'UnityEngine*.dll' | Sort-Object Name | ForEach-Object FullName)
foreach($p in @($refs)+@($csc)){if(-not(Test-Path -LiteralPath $p -PathType Leaf)){throw "Missing: $p"}}
$out=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$dll=Join-Path $out 'StrandedDeepBetterLabels.dll'
$test=Join-Path $out 'InputCaptureTests.exe'
& $csc /nologo /target:exe /langversion:5 /optimize+ /codepage:65001 ("/out:$test") (Join-Path $PSScriptRoot 'Source\InputCapture.cs') (Join-Path $PSScriptRoot 'Tests\InputCaptureTests.cs')
if($LASTEXITCODE -ne 0){throw 'Input test compilation failed'}
& $test
if($LASTEXITCODE -ne 0){throw 'Input tests failed'}
$languageTest=Join-Path $out 'LanguagePolicyTests.exe'
& $csc /nologo /target:exe /langversion:5 /optimize+ /codepage:65001 ("/out:$languageTest") (Join-Path $PSScriptRoot 'Source\LanguagePolicy.cs') (Join-Path $PSScriptRoot 'Tests\LanguagePolicyTests.cs')
if($LASTEXITCODE -ne 0){throw 'Language test compilation failed'}
& $languageTest
if($LASTEXITCODE -ne 0){throw 'Language tests failed'}
$argsList=@('/nologo','/target:library','/langversion:5','/optimize+','/debug-','/codepage:65001',("/out:$dll"))
$argsList+=@($refs | ForEach-Object {'/reference:'+$_})
$argsList+=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Source') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
& $csc @argsList
if($LASTEXITCODE -ne 0){throw 'Build failed'}
Get-FileHash -LiteralPath $dll -Algorithm SHA256
