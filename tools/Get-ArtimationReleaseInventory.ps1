param(
    [string]$RepositoryPath = (Join-Path $PSScriptRoot '..'),
    [string]$OutputPath
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath $RepositoryPath).Path
if (-not $OutputPath) { $OutputPath = Join-Path $repository '.arty-work/step241M-repository-sbom.cdx.json' }
$components = @{}
foreach ($directory in @(Get-ChildItem (Join-Path $repository 'apps'), (Join-Path $repository 'shared') -Directory)) {
    foreach ($project in @(Get-ChildItem -LiteralPath $directory.FullName -Filter '*.csproj' -File)) {
        $asset = Join-Path $project.DirectoryName 'obj/project.assets.json'
        if (-not (Test-Path -LiteralPath $asset)) { throw "Restore production project before generating inventory: $($project.Name)" }
        $data = [IO.File]::ReadAllText($asset) | ConvertFrom-Json -AsHashtable
        foreach ($library in $data.libraries.GetEnumerator()) {
            if ($library.Value.type -ne 'package') { continue }
            $parts = $library.Key.Split('/')
            $reference = 'pkg:nuget/' + [Uri]::EscapeDataString($parts[0]) + '@' + [Uri]::EscapeDataString($parts[1])
            $components[$reference] = @{ type='library'; name=$parts[0]; version=$parts[1]; purl=$reference; 'bom-ref'=$reference; scope='required' }
        }
    }
}
$lockPath = Join-Path $repository 'apps/arty-portal/package-lock.json'
$lock = [IO.File]::ReadAllText($lockPath) | ConvertFrom-Json -AsHashtable
foreach ($package in $lock.packages.GetEnumerator()) {
    if (-not $package.Key -or -not $package.Value.version) { continue }
    $name = $package.Key -replace '^.*node_modules/', ''
    $reference = 'pkg:npm/' + ($name -replace '^@', '%40') + '@' + $package.Value.version
    $scope = if ($package.Value.dev) { 'optional' } else { 'required' }
    if ($components.ContainsKey($reference) -and $components[$reference].scope -eq 'required') { $scope = 'required' }
    $components[$reference] = @{ type='library'; name=$name; version=$package.Value.version; purl=$reference; 'bom-ref'=$reference; scope=$scope }
}
$commit = git -C $repository rev-parse HEAD
$dirty = @((git -C $repository status --porcelain)).Count -gt 0
$bom = @{
    bomFormat='CycloneDX'; specVersion='1.6'; serialNumber='urn:uuid:' + [guid]::NewGuid(); version=1
    metadata=@{
        timestamp=[DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
        component=@{type='application';name='ARTY repository dependency inventory';version=$commit}
        properties=@(
            @{name='arty:inventory:scope';value='Resolved production .NET assets and portal lockfile, including portal development dependencies. No deployed OS/container/Chromium binary, certificate, external-service or complete license attestation.'},
            @{name='arty:source:working-tree-dirty';value=([string]$dirty).ToLowerInvariant()},
            @{name='arty:portal-lock:sha256';value=(Get-FileHash -LiteralPath $lockPath -Algorithm SHA256).Hash}
        )
    }
    components=@($components.Keys | Sort-Object | ForEach-Object {$components[$_]})
}
[IO.File]::WriteAllText([IO.Path]::GetFullPath($OutputPath), ($bom | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
[pscustomobject]@{Components=$components.Count;Output=$OutputPath;SHA256=(Get-FileHash -LiteralPath $OutputPath -Algorithm SHA256).Hash}