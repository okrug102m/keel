# Builds both self-contained NuGet packages into artifacts/ and verifies the important entries.
# Usage: pwsh ./build/pack.ps1 [-Configuration Release]
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "artifacts"

Remove-Item $output -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $output | Out-Null

$projects = @(
    "src/Keel.Wpf/Keel.Wpf.csproj",
    "src/Keel.Avalonia/Keel.Avalonia.csproj",
    "src/Keel.Testing/Keel.Testing.csproj"
)

foreach ($project in $projects) {
    Write-Host "packing $project"
    dotnet pack (Join-Path $root $project) -c $Configuration -o $output
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet pack failed for $project"
    }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem

function Assert-Package {
    param(
        [string]$Name,
        [string[]]$Entries
    )

    $package = Get-ChildItem $output -File -Filter "$Name.*.nupkg" |
        Where-Object { $_.Name -match ("^" + [regex]::Escape($Name) + "\.\d") } |
        Select-Object -First 1
    if ($null -eq $package) {
        throw "package $Name was not produced"
    }

    $archive = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
    try {
        $names = $archive.Entries | ForEach-Object { $_.FullName }
        foreach ($entry in $Entries) {
            if ($names -notcontains $entry) {
                throw "missing '$entry' in $($package.Name)"
            }
        }
    }
    finally {
        $archive.Dispose()
    }

    Write-Host "verified $($package.Name)"
}

Assert-Package "Keel.Wpf" @(
    "lib/net10.0-windows7.0/Keel.dll",
    "lib/net10.0-windows7.0/Keel.xml",
    "lib/net10.0-windows7.0/Keel.Wpf.dll",
    "lib/net10.0-windows7.0/Keel.Wpf.xml",
    "analyzers/dotnet/cs/Keel.Generators.dll",
    "analyzers/dotnet/cs/Keel.Wpf.Generators.dll",
    "README.md",
    "icon.png"
)

Assert-Package "Keel.Avalonia" @(
    "lib/net10.0/Keel.dll",
    "lib/net10.0/Keel.xml",
    "lib/net10.0/Keel.Avalonia.dll",
    "lib/net10.0/Keel.Avalonia.xml",
    "analyzers/dotnet/cs/Keel.Generators.dll",
    "analyzers/dotnet/cs/Keel.Avalonia.Generators.dll",
    "README.md",
    "icon.png"
)

# Без Keel.dll: ядро приходит из платформенного пакета, который приложение и так несёт.
Assert-Package "Keel.Testing" @(
    "lib/net10.0/Keel.Testing.dll",
    "lib/net10.0/Keel.Testing.xml",
    "README.md",
    "icon.png"
)

Write-Host "packages are in $output"
