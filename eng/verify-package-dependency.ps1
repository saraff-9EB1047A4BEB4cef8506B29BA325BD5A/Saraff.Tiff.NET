param(
    [Parameter(Mandatory = $true)]
    [string] $PackagePath,

    [Parameter(Mandatory = $true)]
    [string] $ExpectedVersion,

    [string] $DependencyId = "Saraff.Tiff"
)

$ErrorActionPreference = "Stop"

$resolved = Resolve-Path -LiteralPath $PackagePath
Add-Type -AssemblyName System.IO.Compression.FileSystem

$zip = [System.IO.Compression.ZipFile]::OpenRead($resolved)
try {
    $entry = $zip.Entries | Where-Object { $_.FullName -like "*.nuspec" } | Select-Object -First 1
    if ($null -eq $entry) {
        throw "No .nuspec file was found in '$PackagePath'."
    }

    $reader = New-Object System.IO.StreamReader($entry.Open())
    try {
        [xml] $nuspec = $reader.ReadToEnd()
    }
    finally {
        $reader.Dispose()
    }
}
finally {
    $zip.Dispose()
}

$dependencies = @()
if ($null -ne $nuspec.package.metadata.dependencies.group) {
    $dependencies += @($nuspec.package.metadata.dependencies.group | ForEach-Object { $_.dependency })
}
if ($null -ne $nuspec.package.metadata.dependencies.dependency) {
    $dependencies += @($nuspec.package.metadata.dependencies.dependency)
}

$declaredDependencies = @($dependencies | Where-Object { $_.id -eq $DependencyId })
if ($declaredDependencies.Count -eq 0) {
    throw "The package '$PackagePath' does not declare a dependency on '$DependencyId'."
}

foreach ($dependency in $declaredDependencies) {
    if ($dependency.version -ne $ExpectedVersion) {
        throw "The package '$PackagePath' depends on '$DependencyId' $($dependency.version), expected $ExpectedVersion."
    }
}

Write-Host "Dependency check passed: '$PackagePath' depends on '$DependencyId' $ExpectedVersion."
