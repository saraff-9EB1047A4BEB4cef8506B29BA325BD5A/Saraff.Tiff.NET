param(
    [Parameter(Mandatory = $true)]
    [string] $PackageVersion,

    [string] $PackageId = "Saraff.Tiff"
)

$ErrorActionPreference = "Stop"

$flatId = $PackageId.ToLowerInvariant()
$url = "https://api.nuget.org/v3-flatcontainer/$flatId/$PackageVersion/$flatId.$PackageVersion.nupkg"
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) "saraff-tiff-published-$PackageVersion"
$packagePath = Join-Path $tempRoot "$PackageId.$PackageVersion.nupkg"
$extractPath = Join-Path $tempRoot "extract"

Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $tempRoot | Out-Null

try {
    Invoke-WebRequest -Uri $url -OutFile $packagePath -UseBasicParsing -ErrorAction Stop
}
catch {
    if ($_.Exception.Response.StatusCode -eq [System.Net.HttpStatusCode]::NotFound) {
        Write-Host "Published package '$PackageId' $PackageVersion was not found; it will be pushed by this run."
        exit 0
    }
    throw
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory($packagePath, $extractPath)
$dll = Get-ChildItem -LiteralPath $extractPath -Recurse -File -Filter "$PackageId.dll" |
    Where-Object { $_.FullName -match "netstandard2\.0" } |
    Select-Object -First 1
if ($null -eq $dll) {
    throw "The published package '$PackageId' $PackageVersion does not contain a netstandard2.0 '$PackageId.dll'."
}

$assembly = [System.Reflection.Assembly]::LoadFile($dll.FullName)
$type = $assembly.GetType("Saraff.Tiff.Core.TiffCodecBlockInfo", $false)
if ($null -eq $type) {
    throw "The published '$PackageId' $PackageVersion does not contain Saraff.Tiff.Core.TiffCodecBlockInfo and is incompatible with the CCITT package."
}

Write-Host "Published core check passed: '$PackageId' $PackageVersion contains TiffCodecBlockInfo."
