param(
    [string]$ReferenceDirectory = (Join-Path $env:USERPROFILE '.nuget/packages/krafs.rimworld.ref/1.6.4871/ref/net472'),
    [string]$WorkshopDirectory = 'D:/Steam/steamapps/workshop/content/294100'
)
$ErrorActionPreference = 'Stop'
$sdk = dotnet --list-sdks | Select-Object -Last 1
if ($sdk -notmatch '^([^ ]+) \[(.+)\]$') { throw 'No .NET SDK with Roslyn found.' }
$compiler = Join-Path $matches[2] "$($matches[1])/Roslyn/bincore/csc.dll"
$outputDirectory = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../LoadFolders/RobCo/Assemblies'))
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$output = Join-Path $outputDirectory 'FIP_RobCo_SynthGeneration.dll'
if (!(Test-Path -LiteralPath (Join-Path $ReferenceDirectory 'Assembly-CSharp.dll'))) {
    throw "Missing RimWorld reference assemblies at $ReferenceDirectory"
}
$references = @(Get-ChildItem -LiteralPath $ReferenceDirectory -Filter '*.dll' | ForEach-Object FullName)
$references += Join-Path $WorkshopDirectory '2009463077/1.6/Assemblies/0Harmony.dll'
$sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
$arguments = @($compiler,'-nologo','-nostdlib+','-langversion:latest','-target:library',"-out:$output")
$arguments += $references | ForEach-Object { "-reference:$_" }
$arguments += $sources
& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "Build failed: $output" }
Write-Output "Built $output"
