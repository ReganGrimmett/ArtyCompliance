[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $CatalogPath,

    [Parameter(Mandatory)]
    [string] $SnapshotDate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$utf8NoBom =
    New-Object System.Text.UTF8Encoding($false)

$releaseKey =
    "ARTY-CMMC-2026.08-OBJECTIVES-V1"

$versionLabel =
    "32 CFR Part 170 - Arty Objective Baseline 2026.08"

$nist171aCsvUri =
    "https://csrc.nist.gov/files/pubs/sp/800/171/a/final/docs/sp800-171a-assessment-procedures.csv"

$nist172aCsvUri =
    "https://csrc.nist.gov/files/pubs/sp/800/172/a/final/docs/sp800-172A-assessment-procedures.csv"

$workRoot =
    Join-Path `
        ([System.IO.Path]::GetTempPath()) `
        ("arty-cmmc-objectives-" + [Guid]::NewGuid().ToString("N"))

[System.IO.Directory]::CreateDirectory(
    $workRoot) |
    Out-Null

$nist171aCsvPath =
    Join-Path `
        $workRoot `
        "sp800-171a-assessment-procedures.csv"

$nist172aCsvPath =
    Join-Path `
        $workRoot `
        "sp800-172a-assessment-procedures.csv"

function Get-Sha256File {
    param(
        [Parameter(Mandatory)]
        [string] $Path
    )

    return (
        Get-FileHash `
            -Path $Path `
            -Algorithm SHA256
    ).Hash.ToLowerInvariant()
}

function Get-Sha256Text {
    param(
        [Parameter(Mandatory)]
        [string] $Text
    )

    $algorithm =
        [System.Security.Cryptography.SHA256]::Create()

    try {
        $bytes =
            [System.Text.Encoding]::UTF8.GetBytes(
                $Text)

        $hash =
            $algorithm.ComputeHash(
                $bytes)

        return (
            [System.BitConverter]::ToString(
                $hash)
        ).Replace(
            "-",
            ""
        ).ToLowerInvariant()
    }
    finally {
        $algorithm.Dispose()
    }
}

function Normalize-Text {
    param(
        [AllowNull()]
        [string] $Value
    )

    if ([string]::IsNullOrWhiteSpace(
            $Value))
    {
        return $null
    }

    return [regex]::Replace(
        $Value.Trim(),
        "\s+",
        " ")
}

function Normalize-ObjectiveIdentifier {
    param(
        [Parameter(Mandatory)]
        [string] $Identifier
    )

    $value =
        [regex]::Replace(
            $Identifier.Trim(),
            "\s+",
            "")

    # NIST 171A CSV contains 3.12.4.[h].
    # Canonicalize it to 3.12.4[h].
    $value =
        [regex]::Replace(
            $value,
            "^(\d+\.\d+\.\d+[a-z]?)\.\[",
            '$1[',
            [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)

    return $value
}

function Get-NormalizedObjectiveRows {
    param(
        [Parameter(Mandatory)]
        [object[]] $Rows,

        [Parameter(Mandatory)]
        [string] $SourceName
    )

    $seen =
        @{}

    $result =
        New-Object System.Collections.ArrayList

    foreach ($row in $Rows) {
        $rawIdentifier =
            [string]$row.Identifier

        if ([string]::IsNullOrWhiteSpace(
                $rawIdentifier))
        {
            continue
        }

        $identifier =
            Normalize-ObjectiveIdentifier `
                -Identifier $rawIdentifier

        $objective =
            Normalize-Text `
                -Value ([string]$row.'Assessment Objective')

        if ([string]::IsNullOrWhiteSpace(
                $objective))
        {
            continue
        }

        if ($seen.ContainsKey(
                $identifier))
        {
            if (-not [string]::Equals(
                    [string]$seen[$identifier],
                    $objective,
                    [StringComparison]::Ordinal))
            {
                throw "$SourceName contains divergent duplicate objective '$identifier'."
            }

            continue
        }

        $seen[$identifier] =
            $objective

        [void]$result.Add(
            [pscustomobject][ordered]@{
                Identifier =
                    $identifier

                Objective =
                    $objective
            })
    }

    return @($result)
}

function Set-NoteProperty {
    param(
        [Parameter(Mandatory)]
        [psobject] $Target,

        [Parameter(Mandatory)]
        [string] $Name,

        [AllowNull()]
        $Value
    )

    if (
        $null -eq
        $Target.PSObject.Properties[$Name]
    ) {
        $Target |
            Add-Member `
                -MemberType NoteProperty `
                -Name $Name `
                -Value $Value

        return
    }

    $Target.$Name =
        $Value
}

function Get-BaseRequirementIdentifier {
    param(
        [Parameter(Mandatory)]
        [string] $Code
    )

    $index =
        $Code.IndexOf(
            "-",
            [StringComparison]::Ordinal)

    if (
        $index -lt 0 -or
        $index + 1 -ge $Code.Length
    ) {
        throw "Unable to derive requirement identifier from '$Code'."
    }

    return $Code.Substring(
        $index + 1)
}

function Get-171ObjectivesForBase {
    param(
        [Parameter(Mandatory)]
        [string] $BaseIdentifier,

        [Parameter(Mandatory)]
        [object[]] $Rows
    )

    $escaped =
        [regex]::Escape(
            $BaseIdentifier)

    $lettered =
        @(
            $Rows |
                Where-Object {
                    $_.Identifier -match
                        "^$escaped\[[^\]]+\]$"
                }
        )

    if ($lettered.Count -gt 0) {
        return $lettered
    }

    $singleton =
        @(
            $Rows |
                Where-Object {
                    [string]::Equals(
                        [string]$_.Identifier,
                        $BaseIdentifier,
                        [StringComparison]::Ordinal) -and
                    [string]$_.Objective -notmatch
                        '^\s*Determine\s+if\s*:?\s*$'
                }
        )

    if ($singleton.Count -ne 1) {
        throw "Expected exactly one singleton SP 800-171A objective for '$BaseIdentifier'; found $($singleton.Count)."
    }

    return $singleton
}

function Get-172ObjectivesForBase {
    param(
        [Parameter(Mandatory)]
        [string] $BaseIdentifier,

        [Parameter(Mandatory)]
        [object[]] $Rows
    )

    $escaped =
        [regex]::Escape(
            $BaseIdentifier)

    return @(
        $Rows |
            Where-Object {
                $_.Identifier -match
                    "^$escaped(?:_ODP)?\[[^\]]+\]$"
            }
    )
}

function Get-CanonicalObjectiveIdentifier {
    param(
        [Parameter(Mandatory)]
        [string] $BaseIdentifier,

        [Parameter(Mandatory)]
        [string] $ObjectiveIdentifier
    )

    if ([string]::Equals(
            $BaseIdentifier,
            $ObjectiveIdentifier,
            [StringComparison]::Ordinal))
    {
        return "$BaseIdentifier[a]"
    }

    if (-not $ObjectiveIdentifier.StartsWith(
            $BaseIdentifier,
            [StringComparison]::Ordinal))
    {
        throw "Objective '$ObjectiveIdentifier' does not belong to '$BaseIdentifier'."
    }

    return $ObjectiveIdentifier
}

function Get-ObjectiveDescription {
    param(
        [Parameter(Mandatory)]
        [string] $BaseIdentifier,

        [Parameter(Mandatory)]
        [psobject] $Row
    )

    $description =
        [string]$Row.Objective

    if ([string]::Equals(
            [string]$Row.Identifier,
            $BaseIdentifier,
            [StringComparison]::Ordinal))
    {
        $description =
            [regex]::Replace(
                $description,
                '^\s*Determine\s+if\s+',
                '',
                [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    }

    return $description.Trim()
}

function New-AssessmentObjective {
    param(
        [Parameter(Mandatory)]
        [string] $LogicalKey,

        [Parameter(Mandatory)]
        [string] $Identifier,

        [Parameter(Mandatory)]
        [string] $Code,

        [Parameter(Mandatory)]
        [string] $Description,

        [Parameter(Mandatory)]
        [string] $SourceReference,

        [Parameter(Mandatory)]
        [string] $ObjectiveType
    )

    $title =
        if (
            [string]::Equals(
                $ObjectiveType,
                "ODP",
                [StringComparison]::Ordinal)
        ) {
            "Organization-defined parameter $Identifier"
        }
        else {
            "Assessment objective $Identifier"
        }

    return [pscustomobject][ordered]@{
        logicalKey =
            $LogicalKey

        identifier =
            $Identifier

        code =
            $Code

        title =
            $title

        description =
            $Description

        sourceReference =
            $SourceReference

        objectiveType =
            $ObjectiveType
    }
}

try {
    Invoke-WebRequest `
        -Uri $nist171aCsvUri `
        -OutFile $nist171aCsvPath `
        -UseBasicParsing

    Invoke-WebRequest `
        -Uri $nist172aCsvUri `
        -OutFile $nist172aCsvPath `
        -UseBasicParsing

    $rows171 =
        @(
            Get-NormalizedObjectiveRows `
                -Rows @(
                    Import-Csv `
                        -Path $nist171aCsvPath
                ) `
                -SourceName "NIST SP 800-171A"
        )

    $rows172 =
        @(
            Get-NormalizedObjectiveRows `
                -Rows @(
                    Import-Csv `
                        -Path $nist172aCsvPath
                ) `
                -SourceName "NIST SP 800-172A"
        )

    $resolvedCatalogPath =
        [System.IO.Path]::GetFullPath(
            $CatalogPath)

    $catalog =
        Get-Content `
            -Path $resolvedCatalogPath `
            -Raw |
        ConvertFrom-Json

    if (
        $catalog.schemaVersion -ne 1 -and
        $catalog.schemaVersion -ne 2
    ) {
        throw "Unsupported source CMMC catalog schema '$($catalog.schemaVersion)'."
    }

    $level1 =
        $catalog.frameworks |
        Where-Object {
            $_.code -eq "CMMC-L1"
        } |
        Select-Object -First 1

    $level2 =
        $catalog.frameworks |
        Where-Object {
            $_.code -eq "CMMC-L2-R2"
        } |
        Select-Object -First 1

    $level3 =
        $catalog.frameworks |
        Where-Object {
            $_.code -eq "CMMC-L3-R2"
        } |
        Select-Object -First 1

    if (
        $null -eq $level1 -or
        $null -eq $level2 -or
        $null -eq $level3
    ) {
        throw "The baseline catalog must contain CMMC Levels 1, 2, and 3."
    }

    $level1Map = @{
        "AC.L1-b.1.i" =
            @("3.1.1")

        "AC.L1-b.1.ii" =
            @("3.1.2")

        "AC.L1-b.1.iii" =
            @("3.1.20")

        "AC.L1-b.1.iv" =
            @("3.1.22")

        "IA.L1-b.1.v" =
            @("3.5.1")

        "IA.L1-b.1.vi" =
            @("3.5.2")

        "MP.L1-b.1.vii" =
            @("3.8.3")

        "PE.L1-b.1.viii" =
            @("3.10.1")

        "PE.L1-b.1.ix" =
            @(
                "3.10.3",
                "3.10.4",
                "3.10.5"
            )

        "SC.L1-b.1.x" =
            @("3.13.1")

        "SC.L1-b.1.xi" =
            @("3.13.5")

        "SI.L1-b.1.xii" =
            @("3.14.1")

        "SI.L1-b.1.xiii" =
            @("3.14.2")

        "SI.L1-b.1.xiv" =
            @("3.14.4")

        "SI.L1-b.1.xv" =
            @("3.14.5")
    }

    foreach ($requirement in $level1.requirements) {
        if (-not $level1Map.ContainsKey(
                [string]$requirement.code))
        {
            throw "Missing CMMC Level 1 mapping for '$($requirement.code)'."
        }

        $objectives =
            New-Object System.Collections.ArrayList

        $ordinal =
            0

        foreach (
            $baseIdentifier
            in $level1Map[
                [string]$requirement.code
            ])
        {
            $sourceObjectives =
                @(
                    Get-171ObjectivesForBase `
                        -BaseIdentifier $baseIdentifier `
                        -Rows $rows171
                )

            foreach ($row in $sourceObjectives) {
                $ordinal++

                if ($ordinal -gt 26) {
                    throw "Level 1 requirement '$($requirement.code)' exceeds supported objective lettering."
                }

                $letter =
                    [char](
                        [int][char]'a' +
                        $ordinal -
                        1)

                $identifier =
                    "[$letter]"

                $description =
                    Get-ObjectiveDescription `
                        -BaseIdentifier $baseIdentifier `
                        -Row $row

                $description =
                    [regex]::Replace(
                        $description,
                        "\bCUI\b",
                        "FCI",
                        [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)

                [void]$objectives.Add(
                    (
                        New-AssessmentObjective `
                            -LogicalKey (
                                "cmmc-l1:{0}:{1}" -f
                                    $requirement.code,
                                    $identifier
                            ) `
                            -Identifier $identifier `
                            -Code (
                                "{0}{1}" -f
                                    $requirement.code,
                                    $identifier
                            ) `
                            -Description $description `
                            -SourceReference (
                                "NIST SP 800-171A June 2018 {0}" -f
                                    $row.Identifier
                            ) `
                            -ObjectiveType "DeterminationStatement"
                    ))
            }
        }

        Set-NoteProperty `
            -Target $requirement `
            -Name "objectives" `
            -Value @($objectives)
    }

    $level1ObjectiveCount =
        [int](
            (
                $level1.requirements |
                    ForEach-Object {
                        @($_.objectives).Count
                    } |
                    Measure-Object -Sum
            ).Sum
        )

    if ($level1ObjectiveCount -ne 59) {
        throw "Expected 59 CMMC Level 1 assessment objectives; found $level1ObjectiveCount."
    }

    $level1FamilyCount =
        @(
            $level1.requirements |
                Select-Object `
                    -ExpandProperty familyCode `
                    -Unique
        ).Count

    if ($level1FamilyCount -ne 6) {
        throw "Expected 6 CMMC Level 1 domains; found $level1FamilyCount."
    }

    $level2ObjectiveCount =
        0

    foreach ($requirement in $level2.requirements) {
        $baseIdentifier =
            Get-BaseRequirementIdentifier `
                -Code ([string]$requirement.code)

        $sourceObjectives =
            @(
                Get-171ObjectivesForBase `
                    -BaseIdentifier $baseIdentifier `
                    -Rows $rows171
            )

        $objectives =
            New-Object System.Collections.ArrayList

        foreach ($row in $sourceObjectives) {
            $canonicalIdentifier =
                Get-CanonicalObjectiveIdentifier `
                    -BaseIdentifier $baseIdentifier `
                    -ObjectiveIdentifier ([string]$row.Identifier)

            $suffix =
                $canonicalIdentifier.Substring(
                    $baseIdentifier.Length)

            $description =
                Get-ObjectiveDescription `
                    -BaseIdentifier $baseIdentifier `
                    -Row $row

            [void]$objectives.Add(
                (
                    New-AssessmentObjective `
                        -LogicalKey (
                            "nist-sp800-171a:{0}" -f
                                $canonicalIdentifier
                        ) `
                        -Identifier $canonicalIdentifier `
                        -Code (
                            "{0}{1}" -f
                                $requirement.code,
                                $suffix
                        ) `
                        -Description $description `
                        -SourceReference (
                            "NIST SP 800-171A June 2018 {0}" -f
                                $row.Identifier
                        ) `
                        -ObjectiveType "DeterminationStatement"
                ))
        }

        $level2ObjectiveCount +=
            $objectives.Count

        Set-NoteProperty `
            -Target $requirement `
            -Name "objectives" `
            -Value @($objectives)
    }

    if ($level2ObjectiveCount -ne 320) {
        throw "Expected 320 CMMC Level 2 assessment objectives; found $level2ObjectiveCount."
    }

    $level3PrerequisiteObjectiveCount =
        0

    $level3EnhancedObjectiveCount =
        0

    foreach ($requirement in $level3.requirements) {
        $baseIdentifier =
            Get-BaseRequirementIdentifier `
                -Code ([string]$requirement.code)

        if (
            [string]$requirement.code -match
                "\.L3-"
        ) {
            $sourceObjectives =
                @(
                    Get-172ObjectivesForBase `
                        -BaseIdentifier $baseIdentifier `
                        -Rows $rows172
                )

            if ($sourceObjectives.Count -eq 0) {
                throw "No SP 800-172A objectives were found for '$($requirement.code)'."
            }

            $objectives =
                New-Object System.Collections.ArrayList

            foreach ($row in $sourceObjectives) {
                $identifier =
                    [string]$row.Identifier

                $suffix =
                    $identifier.Substring(
                        $baseIdentifier.Length)

                $objectiveType =
                    if (
                        $identifier -match
                            "_ODP\["
                    ) {
                        "ODP"
                    }
                    else {
                        "DeterminationStatement"
                    }

                [void]$objectives.Add(
                    (
                        New-AssessmentObjective `
                            -LogicalKey (
                                "nist-sp800-172a:{0}" -f
                                    $identifier
                            ) `
                            -Identifier $identifier `
                            -Code (
                                "{0}{1}" -f
                                    $requirement.code,
                                    $suffix
                            ) `
                            -Description ([string]$row.Objective) `
                            -SourceReference (
                                "NIST SP 800-172A March 2022 {0}" -f
                                    $identifier
                            ) `
                            -ObjectiveType $objectiveType
                    ))
            }

            $level3EnhancedObjectiveCount +=
                $objectives.Count

            Set-NoteProperty `
                -Target $requirement `
                -Name "objectives" `
                -Value @($objectives)

            continue
        }

        $sourceObjectives =
            @(
                Get-171ObjectivesForBase `
                    -BaseIdentifier $baseIdentifier `
                    -Rows $rows171
            )

        $objectives =
            New-Object System.Collections.ArrayList

        foreach ($row in $sourceObjectives) {
            $canonicalIdentifier =
                Get-CanonicalObjectiveIdentifier `
                    -BaseIdentifier $baseIdentifier `
                    -ObjectiveIdentifier ([string]$row.Identifier)

            $suffix =
                $canonicalIdentifier.Substring(
                    $baseIdentifier.Length)

            $description =
                Get-ObjectiveDescription `
                    -BaseIdentifier $baseIdentifier `
                    -Row $row

            [void]$objectives.Add(
                (
                    New-AssessmentObjective `
                        -LogicalKey (
                            "nist-sp800-171a:{0}" -f
                                $canonicalIdentifier
                        ) `
                        -Identifier $canonicalIdentifier `
                        -Code (
                            "{0}{1}" -f
                                $requirement.code,
                                $suffix
                        ) `
                        -Description $description `
                        -SourceReference (
                            "NIST SP 800-171A June 2018 {0}" -f
                                $row.Identifier
                        ) `
                        -ObjectiveType "DeterminationStatement"
                ))
        }

        $level3PrerequisiteObjectiveCount +=
            $objectives.Count

        Set-NoteProperty `
            -Target $requirement `
            -Name "objectives" `
            -Value @($objectives)
    }

    if ($level3PrerequisiteObjectiveCount -ne 320) {
        throw "Expected 320 Level 2 prerequisite objectives in Level 3; found $level3PrerequisiteObjectiveCount."
    }

    if ($level3EnhancedObjectiveCount -ne 101) {
        throw "Expected 101 CMMC Level 3 enhanced assessment objectives/ODPs; found $level3EnhancedObjectiveCount."
    }

    $level3ObjectiveCount =
        $level3PrerequisiteObjectiveCount +
        $level3EnhancedObjectiveCount

    if ($level3ObjectiveCount -ne 421) {
        throw "Expected 421 cumulative Level 3 assessment objectives; found $level3ObjectiveCount."
    }

    $level3OdpCount =
        @(
            $level3.requirements |
                ForEach-Object {
                    @($_.objectives)
                } |
                Where-Object {
                    $_.objectiveType -eq "ODP"
                }
        ).Count

    if ($level3OdpCount -ne 22) {
        throw "Expected 22 Level 3 ODP nodes; found $level3OdpCount."
    }

    foreach ($framework in $catalog.frameworks) {
        Set-NoteProperty `
            -Target $framework `
            -Name "releaseKey" `
            -Value $releaseKey

        $framework.versionLabel =
            $versionLabel
    }

    $sources =
        @(
            $catalog.sources |
                Where-Object {
                    $_.uri -ne $nist171aCsvUri -and
                    $_.uri -ne $nist172aCsvUri
                }
        )

    $sources +=
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-171A June 2018 assessment procedures CSV"

            role =
                "StructuredAssessmentProcedureSource"

            uri =
                $nist171aCsvUri

            sha256 =
                Get-Sha256File `
                    -Path $nist171aCsvPath
        }

    $sources +=
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-172A March 2022 assessment procedures CSV"

            role =
                "StructuredAssessmentProcedureSource"

            uri =
                $nist172aCsvUri

            sha256 =
                Get-Sha256File `
                    -Path $nist172aCsvPath
        }

    if ($sources.Count -ne 11) {
        throw "Expected 11 CMMC provenance sources after objective import; found $($sources.Count)."
    }

    $withoutFingerprint =
        [ordered]@{
            schemaVersion =
                2

            policyProfile =
                [string]$catalog.policyProfile

            snapshotDate =
                $SnapshotDate

            sources =
                @($sources)

            frameworks =
                @($catalog.frameworks)
        }

    $canonical =
        $withoutFingerprint |
        ConvertTo-Json `
            -Depth 50 `
            -Compress

    $fingerprint =
        Get-Sha256Text `
            -Text $canonical

    $output =
        [ordered]@{
            schemaVersion =
                2

            policyProfile =
                [string]$catalog.policyProfile

            snapshotDate =
                $SnapshotDate

            catalogFingerprint =
                $fingerprint

            sources =
                @($sources)

            frameworks =
                @($catalog.frameworks)
        }

    [System.IO.File]::WriteAllText(
        $resolvedCatalogPath,
        (
            $output |
            ConvertTo-Json `
                -Depth 50
        ) + [Environment]::NewLine,
        $utf8NoBom)

    [pscustomobject]@{
        ReleaseKey =
            $releaseKey

        Level1Requirements =
            @($level1.requirements).Count

        Level1Domains =
            $level1FamilyCount

        Level1Objectives =
            $level1ObjectiveCount

        Level2Requirements =
            @($level2.requirements).Count

        Level2Objectives =
            $level2ObjectiveCount

        Level3Requirements =
            @($level3.requirements).Count

        Level3PrerequisiteObjectives =
            $level3PrerequisiteObjectiveCount

        Level3EnhancedObjectives =
            $level3EnhancedObjectiveCount

        Level3Objectives =
            $level3ObjectiveCount

        Level3Odps =
            $level3OdpCount

        ProvenanceSources =
            $sources.Count

        CatalogFingerprint =
            $fingerprint
    }
}
finally {
    if ([System.IO.Directory]::Exists(
            $workRoot))
    {
        [System.IO.Directory]::Delete(
            $workRoot,
            $true)
    }
}