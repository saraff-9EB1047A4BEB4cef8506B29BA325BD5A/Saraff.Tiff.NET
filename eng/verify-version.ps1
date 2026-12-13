[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $PackageVersion,

    [string] $Configuration = "Release",

    [string] $ArtifactsPath = "artifacts",

    [string] $PackageId = "Saraff.Tiff",

    [string] $ProjectDirectory = "src\Saraff.Tiff"
)

$ErrorActionPreference = "Stop"

$numericVersion = ($PackageVersion -split "[-+]")[0]
$parts = @($numericVersion.Split("."))
if ($parts.Count -lt 1 -or $parts.Count -gt 4) {
    throw "Package version '$PackageVersion' has an invalid numeric part."
}
$normalized = @($parts)
while ($normalized.Count -lt 4) {
    $normalized += "0"
}
$expectedAssemblyVersion = [version]::new(
    [int] $normalized[0],
    [int] $normalized[1],
    [int] $normalized[2],
    [int] $normalized[3]
)

$nupkgPath = Join-Path $ArtifactsPath "$PackageId.$PackageVersion.nupkg"
if (-not (Test-Path -LiteralPath $nupkgPath)) {
    throw "Package file was not found: $nupkgPath"
}

if (-not ("System.IO.Compression.ZipFile" -as [type])) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
}
$archive = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $nupkgPath))
try {
    $nuspecEntry = $archive.Entries | Where-Object { $_.FullName -like "*.nuspec" } | Select-Object -First 1
    if ($null -eq $nuspecEntry) {
        throw "The package does not contain a .nuspec file."
    }
    $stream = $nuspecEntry.Open()
    try {
        $reader = New-Object System.IO.StreamReader($stream)
        try {
            [xml] $document = $reader.ReadToEnd()
        } finally {
            $reader.Dispose()
        }
    } finally {
        $stream.Dispose()
    }
    $nuspecVersion = [string] $document.package.metadata.version
    if ($nuspecVersion -ne $PackageVersion) {
        throw "Package version mismatch: expected '$PackageVersion', nuspec has '$nuspecVersion'."
    }
} finally {
    $archive.Dispose()
}

$libraryBin = Join-Path (Join-Path $ProjectDirectory "bin") $Configuration
$dlls = @(Get-ChildItem -LiteralPath $libraryBin -Recurse -File -Filter "$PackageId.dll" -ErrorAction SilentlyContinue)
if ($dlls.Count -eq 0) {
    throw "No $PackageId.dll files were found under '$libraryBin'."
}

foreach ($dll in $dlls) {
    $assemblyVersion = [System.Reflection.AssemblyName]::GetAssemblyName($dll.FullName).Version
    if ($assemblyVersion -ne $expectedAssemblyVersion) {
        throw "Assembly version mismatch for '$($dll.FullName)': expected '$expectedAssemblyVersion', found '$assemblyVersion'."
    }

    $fileVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($dll.FullName).FileVersion
    if ($fileVersion -ne $expectedAssemblyVersion.ToString()) {
        throw "File version mismatch for '$($dll.FullName)': expected '$expectedAssemblyVersion', found '$fileVersion'."
    }

    Write-Host "Version OK: $($dll.FullName) -> assembly $assemblyVersion, file $fileVersion"
}

Write-Host "Version check passed: package '$PackageId.$PackageVersion', assembly '$expectedAssemblyVersion'."
