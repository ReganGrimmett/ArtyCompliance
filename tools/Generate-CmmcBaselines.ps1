[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

[Net.ServicePointManager]::SecurityProtocol =
    [Net.SecurityProtocolType]::Tls12

$repoRoot =
    Split-Path -Parent $PSScriptRoot

$outputPath =
    Join-Path `
        $repoRoot `
        "apps\arty-api\Data\Tenant\Frameworks\Baselines\cmmc-baselines.json"

$workRoot =
    Join-Path `
        ([System.IO.Path]::GetTempPath()) `
        ("arty-cmmc-" + [Guid]::NewGuid().ToString("N"))

New-Item `
    -ItemType Directory `
    -Path $workRoot `
    -Force |
    Out-Null

$utf8NoBom =
    New-Object System.Text.UTF8Encoding($false)

$snapshotDate =
    "2026-08-13"

$farUri =
    "https://www.ecfr.gov/api/versioner/v1/full/$snapshotDate/title-48.xml?part=52&section=52.204-21"

$level1MappingUri =
    "https://www.ecfr.gov/api/versioner/v1/full/$snapshotDate/title-32.xml?part=170&section=170.15"

$cmmcModelUri =
    "https://www.ecfr.gov/api/versioner/v1/full/$snapshotDate/title-32.xml?part=170&section=170.14"

$cmmcScoringUri =
    "https://www.ecfr.gov/api/versioner/v1/full/$snapshotDate/title-32.xml?part=170&section=170.24"

$nist171CsvUri =
    "https://csrc.nist.gov/files/pubs/sp/800/171/r2/upd1/final/docs/sp800-171r2-security-reqs.csv"

$nist171PdfUri =
    "https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.800-171r2.pdf"

$nist171AssessmentPdfUri =
    "https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.800-171a.pdf"

$nist172PdfUri =
    "https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.800-172.pdf"

$nist172AssessmentPdfUri =
    "https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.800-172A.pdf"

$farPath =
    Join-Path $workRoot "far-52.204-21.xml"

$level1MappingPath =
    Join-Path $workRoot "cmmc-170.15.xml"

$cmmcModelPath =
    Join-Path $workRoot "cmmc-170.14.xml"

$cmmcScoringPath =
    Join-Path $workRoot "cmmc-170.24.xml"

$nist171CsvPath =
    Join-Path $workRoot "sp800-171r2-security-reqs.csv"

$nist171PdfPath =
    Join-Path $workRoot "NIST.SP.800-171r2.pdf"

$nist171AssessmentPdfPath =
    Join-Path $workRoot "NIST.SP.800-171a.pdf"

$nist172PdfPath =
    Join-Path $workRoot "NIST.SP.800-172.pdf"

$nist172AssessmentPdfPath =
    Join-Path $workRoot "NIST.SP.800-172A.pdf"

function Get-Sha256File {
    param(
        [Parameter(Mandatory)]
        [string]$Path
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
        [string]$Text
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
            "").ToLowerInvariant()
    }
    finally {
        $algorithm.Dispose()
    }
}

function Normalize-Text {
    param(
        [AllowNull()]
        [string]$Value
    )

    if ([string]::IsNullOrWhiteSpace(
            $Value))
    {
        return $null
    }

    return (
        [regex]::Replace(
            $Value,
            "\s+",
            " ")
    ).Trim()
}

function Convert-MarkupToText {
    param(
        [Parameter(Mandatory)]
        [string]$Path
    )

    $markup =
        [System.IO.File]::ReadAllText(
            $Path)

    $withoutTags =
        [regex]::Replace(
            $markup,
            "(?is)<[^>]+>",
            " ")

    $decoded =
        [System.Net.WebUtility]::HtmlDecode(
            $withoutTags)

    return (
        [regex]::Replace(
            $decoded,
            "\s+",
            " ")
    ).Trim()
}

function Download-OfficialSource {
    param(
        [Parameter(Mandatory)]
        [string]$Uri,

        [Parameter(Mandatory)]
        [string]$Path
    )

    Invoke-WebRequest `
        -Uri $Uri `
        -UseBasicParsing `
        -Headers @{
            "User-Agent" =
                "ArtyCompliance-CMMC-Baseline-Generator/1.0"
        } `
        -OutFile $Path
}

function Get-CsvColumn {
    param(
        [Parameter(Mandatory)]
        [object]$Row,

        [Parameter(Mandatory)]
        [string]$ExpectedName,

        [switch]$Optional
    )

    $column =
        $Row.PSObject.Properties.Name |
        Where-Object {
            $_.Trim() -eq $ExpectedName
        } |
        Select-Object -First 1

    if (-not $column) {
        if ($Optional) {
            return $null
        }

        throw "CSV column '$ExpectedName' was not found."
    }

    return $column
}

try {
    Download-OfficialSource `
        -Uri $farUri `
        -Path $farPath

    Download-OfficialSource `
        -Uri $level1MappingUri `
        -Path $level1MappingPath

    Download-OfficialSource `
        -Uri $cmmcModelUri `
        -Path $cmmcModelPath

    Download-OfficialSource `
        -Uri $cmmcScoringUri `
        -Path $cmmcScoringPath

    Download-OfficialSource `
        -Uri $nist171CsvUri `
        -Path $nist171CsvPath

    Download-OfficialSource `
        -Uri $nist171PdfUri `
        -Path $nist171PdfPath

    Download-OfficialSource `
        -Uri $nist171AssessmentPdfUri `
        -Path $nist171AssessmentPdfPath

    Download-OfficialSource `
        -Uri $nist172PdfUri `
        -Path $nist172PdfPath

    Download-OfficialSource `
        -Uri $nist172AssessmentPdfUri `
        -Path $nist172AssessmentPdfPath

    $farText =
        Convert-MarkupToText `
            -Path $farPath

    $level1MappingText =
        Convert-MarkupToText `
            -Path $level1MappingPath

    $cmmcModelText =
        Convert-MarkupToText `
            -Path $cmmcModelPath

    $cmmcScoringText =
        Convert-MarkupToText `
            -Path $cmmcScoringPath

    $familyMap = @{
        "3.1"  = @{ Code = "AC"; Name = "Access Control" }
        "3.2"  = @{ Code = "AT"; Name = "Awareness and Training" }
        "3.3"  = @{ Code = "AU"; Name = "Audit and Accountability" }
        "3.4"  = @{ Code = "CM"; Name = "Configuration Management" }
        "3.5"  = @{ Code = "IA"; Name = "Identification and Authentication" }
        "3.6"  = @{ Code = "IR"; Name = "Incident Response" }
        "3.7"  = @{ Code = "MA"; Name = "Maintenance" }
        "3.8"  = @{ Code = "MP"; Name = "Media Protection" }
        "3.9"  = @{ Code = "PS"; Name = "Personnel Security" }
        "3.10" = @{ Code = "PE"; Name = "Physical Protection" }
        "3.11" = @{ Code = "RA"; Name = "Risk Assessment" }
        "3.12" = @{ Code = "CA"; Name = "Security Assessment" }
        "3.13" = @{ Code = "SC"; Name = "System and Communications Protection" }
        "3.14" = @{ Code = "SI"; Name = "System and Information Integrity" }
    }

    $familyNameByCode = @{}

    foreach ($family in $familyMap.Values) {
        $familyNameByCode[
            $family["Code"]
        ] =
            $family["Name"]
    }

    $level1Map = @(
        [pscustomobject]@{ Roman = "i";    Code = "AC.L1-b.1.i";    FamilyCode = "AC" }
        [pscustomobject]@{ Roman = "ii";   Code = "AC.L1-b.1.ii";   FamilyCode = "AC" }
        [pscustomobject]@{ Roman = "iii";  Code = "AC.L1-b.1.iii";  FamilyCode = "AC" }
        [pscustomobject]@{ Roman = "iv";   Code = "AC.L1-b.1.iv";   FamilyCode = "AC" }
        [pscustomobject]@{ Roman = "v";    Code = "IA.L1-b.1.v";    FamilyCode = "IA" }
        [pscustomobject]@{ Roman = "vi";   Code = "IA.L1-b.1.vi";   FamilyCode = "IA" }
        [pscustomobject]@{ Roman = "vii";  Code = "MP.L1-b.1.vii";  FamilyCode = "MP" }
        [pscustomobject]@{ Roman = "viii"; Code = "PE.L1-b.1.viii"; FamilyCode = "PE" }
        [pscustomobject]@{ Roman = "ix";   Code = "PE.L1-b.1.ix";   FamilyCode = "PE" }
        [pscustomobject]@{ Roman = "x";    Code = "SC.L1-b.1.x";    FamilyCode = "SC" }
        [pscustomobject]@{ Roman = "xi";   Code = "SC.L1-b.1.xi";   FamilyCode = "SC" }
        [pscustomobject]@{ Roman = "xii";  Code = "SI.L1-b.1.xii";  FamilyCode = "SI" }
        [pscustomobject]@{ Roman = "xiii"; Code = "SI.L1-b.1.xiii"; FamilyCode = "SI" }
        [pscustomobject]@{ Roman = "xiv";  Code = "SI.L1-b.1.xiv";  FamilyCode = "SI" }
        [pscustomobject]@{ Roman = "xv";   Code = "SI.L1-b.1.xv";   FamilyCode = "SI" }
    )

    foreach ($mapping in $level1Map) {
        if (
            $level1MappingText.IndexOf(
                $mapping.Code,
                [StringComparison]::Ordinal) -lt 0)
        {
            throw "Current CMMC Level 1 mapping does not contain '$($mapping.Code)'."
        }
    }

    $farStart =
        $farText.IndexOf(
            "(i) Limit information system access",
            [StringComparison]::Ordinal)

    $farEnd =
        $farText.IndexOf(
            "(2) Other requirements",
            $farStart,
            [StringComparison]::Ordinal)

    if ($farStart -lt 0 -or
        $farEnd -le $farStart)
    {
        throw "Unable to isolate FAR 52.204-21(b)(1)."
    }

    $farRequirementsText =
        $farText.Substring(
            $farStart,
            $farEnd - $farStart)

    $level1Requirements =
        New-Object System.Collections.ArrayList

    for (
        $index = 0;
        $index -lt $level1Map.Count;
        $index++
    ) {
        $mapping =
            $level1Map[$index]

        $nextRoman =
            $null

        if ($index + 1 -lt $level1Map.Count) {
            $nextRoman =
                $level1Map[
                    $index + 1
                ].Roman
        }

        if ($nextRoman) {
            $pattern =
                "\(" +
                [regex]::Escape(
                    $mapping.Roman) +
                "\)\s*(?<text>.*?)(?=\(" +
                [regex]::Escape(
                    $nextRoman) +
                "\)\s*)"
        }
        else {
            $pattern =
                "\(" +
                [regex]::Escape(
                    $mapping.Roman) +
                "\)\s*(?<text>.*)$"
        }

        $itemMatch =
            [regex]::Match(
                $farRequirementsText,
                $pattern,
                [System.Text.RegularExpressions.RegexOptions]::Singleline)

        if (-not $itemMatch.Success) {
            throw "Unable to extract FAR requirement ($($mapping.Roman))."
        }

        $statement =
            Normalize-Text `
                $itemMatch.Groups[
                    "text"
                ].Value

        [void]$level1Requirements.Add(
            [pscustomobject][ordered]@{
                logicalKey =
                    "far-52.204-21:b.1.$($mapping.Roman)"
                code =
                    $mapping.Code
                familyCode =
                    $mapping.FamilyCode
                familyName =
                    $familyNameByCode[
                        $mapping.FamilyCode
                    ]
                title =
                    "Requirement $($mapping.Code)"
                description =
                    $statement
                guidance =
                    $null
                sourceKind =
                    "Level1"
                sourceReference =
                    "48 CFR 52.204-21(b)(1)($($mapping.Roman))"
                scoreBearing =
                    $false
                notMetDeduction =
                    0
                specialScoring =
                    $null
            })
    }

    if ($level1Requirements.Count -ne 15) {
        throw "Expected 15 CMMC Level 1 requirements."
    }

    $fivePointCodes = @(
        "AC.L2-3.1.1",
        "AC.L2-3.1.2",
        "AT.L2-3.2.1",
        "AT.L2-3.2.2",
        "AU.L2-3.3.1",
        "CM.L2-3.4.1",
        "CM.L2-3.4.2",
        "IA.L2-3.5.1",
        "IA.L2-3.5.2",
        "IR.L2-3.6.1",
        "IR.L2-3.6.2",
        "MA.L2-3.7.2",
        "MP.L2-3.8.3",
        "PS.L2-3.9.2",
        "PE.L2-3.10.1",
        "PE.L2-3.10.2",
        "CA.L2-3.12.1",
        "CA.L2-3.12.3",
        "SC.L2-3.13.1",
        "SC.L2-3.13.2",
        "SI.L2-3.14.1",
        "SI.L2-3.14.2",
        "SI.L2-3.14.3",
        "AC.L2-3.1.12",
        "AC.L2-3.1.13",
        "AC.L2-3.1.16",
        "AC.L2-3.1.17",
        "AC.L2-3.1.18",
        "AU.L2-3.3.5",
        "CM.L2-3.4.5",
        "CM.L2-3.4.6",
        "CM.L2-3.4.7",
        "CM.L2-3.4.8",
        "IA.L2-3.5.10",
        "MA.L2-3.7.5",
        "MP.L2-3.8.7",
        "RA.L2-3.11.2",
        "SC.L2-3.13.5",
        "SC.L2-3.13.6",
        "SC.L2-3.13.15",
        "SI.L2-3.14.4",
        "SI.L2-3.14.6"
    )

    $threePointCodes = @(
        "AU.L2-3.3.2",
        "MA.L2-3.7.1",
        "MP.L2-3.8.1",
        "MP.L2-3.8.2",
        "PS.L2-3.9.1",
        "RA.L2-3.11.1",
        "CA.L2-3.12.2",
        "AC.L2-3.1.5",
        "AC.L2-3.1.19",
        "MA.L2-3.7.4",
        "MP.L2-3.8.8",
        "SC.L2-3.13.8",
        "SI.L2-3.14.5",
        "SI.L2-3.14.7"
    )

    $specialScoring = @{
        "IA.L2-3.5.3" =
            "MfaPartial3Or5"

        "SC.L2-3.13.11" =
            "EncryptionPartial3Or5"
    }

    $scoringCanonical =
        [regex]::Replace(
            $cmmcScoringText,
            "([A-Z]{2})[-.]L2-\s*",
            '$1.L2-')

    $expectedScoringCodes =
        @(
            $fivePointCodes +
            $threePointCodes +
            @(
                "IA.L2-3.5.3",
                "SC.L2-3.13.11"
            )
        ) |
        Sort-Object -Unique

    foreach ($code in $expectedScoringCodes) {
        if (
            $scoringCanonical.IndexOf(
                $code,
                [StringComparison]::Ordinal) -lt 0)
        {
            throw "CMMC scoring source does not contain '$code'."
        }
    }

    $nistRows =
        Import-Csv `
            -Path $nist171CsvPath

    if (-not $nistRows) {
        throw "NIST SP 800-171 R2 CSV is empty."
    }

    $identifierColumn =
        Get-CsvColumn `
            -Row $nistRows[0] `
            -ExpectedName "Identifier"

    $requirementColumn =
        Get-CsvColumn `
            -Row $nistRows[0] `
            -ExpectedName "Security Requirement"

    $discussionColumn =
        Get-CsvColumn `
            -Row $nistRows[0] `
            -ExpectedName "Discussion" `
            -Optional

    $nistRequirements =
        @(
            $nistRows |
            Where-Object {
                $identifier =
                    $_.PSObject.Properties[
                        $identifierColumn
                    ].Value

                $identifier -match
                    "^\s*\d+\.\d+\.\d+\s*$"
            }
        )

    if ($nistRequirements.Count -ne 110) {
        throw "Expected 110 NIST SP 800-171 R2 requirements; found $($nistRequirements.Count)."
    }

    $level2Requirements =
        New-Object System.Collections.ArrayList

    foreach ($row in $nistRequirements) {
        $identifier =
            Normalize-Text `
                $row.PSObject.Properties[
                    $identifierColumn
                ].Value

        $parts =
            $identifier.Split(".")

        $familyKey =
            "$($parts[0]).$($parts[1])"

        if (-not $familyMap.ContainsKey(
                $familyKey))
        {
            throw "Unknown NIST SP 800-171 family '$familyKey'."
        }

        $family =
            $familyMap[
                $familyKey
            ]

        $familyCode =
            $family["Code"]

        $cmmcCode =
            "$familyCode.L2-$identifier"

        $statement =
            Normalize-Text `
                $row.PSObject.Properties[
                    $requirementColumn
                ].Value

        $discussion =
            $null

        if ($discussionColumn) {
            $discussion =
                Normalize-Text `
                    $row.PSObject.Properties[
                        $discussionColumn
                    ].Value
        }

        $deduction = 1

        if ($fivePointCodes -contains $cmmcCode) {
            $deduction = 5
        }

        if ($threePointCodes -contains $cmmcCode) {
            $deduction = 3
        }

        if ($specialScoring.ContainsKey($cmmcCode)) {
            $deduction = 5
        }

        $special = $null

        if ($specialScoring.ContainsKey($cmmcCode)) {
            $special =
                $specialScoring[$cmmcCode]
        }

        [void]$level2Requirements.Add(
            [pscustomobject][ordered]@{
                logicalKey =
                    "nist-sp800-171-r2:$identifier"
                code =
                    $cmmcCode
                familyCode =
                    $familyCode
                familyName =
                    $family["Name"]
                title =
                    "Requirement $cmmcCode"
                description =
                    $statement
                guidance =
                    $discussion
                sourceKind =
                    "Level2"
                sourceReference =
                    "NIST SP 800-171 R2 $identifier"
                scoreBearing =
                    $true
                notMetDeduction =
                    $deduction
                specialScoring =
                    $special
            })
    }

    if ($level2Requirements.Count -ne 110) {
        throw "Expected 110 CMMC Level 2 requirements."
    }

    $level2Codes =
        @(
            $level2Requirements |
            ForEach-Object {
                $_.code
            }
        )

    if (
        (
            $level2Codes |
            Sort-Object -Unique
        ).Count -ne 110)
    {
        throw "Duplicate CMMC Level 2 requirement identifiers were generated."
    }

    $fiveCount =
        @(
            $level2Requirements |
            Where-Object {
                $_.notMetDeduction -eq 5
            }
        ).Count

    $threeCount =
        @(
            $level2Requirements |
            Where-Object {
                $_.notMetDeduction -eq 3
            }
        ).Count

    $oneCount =
        @(
            $level2Requirements |
            Where-Object {
                $_.notMetDeduction -eq 1
            }
        ).Count

    $level3Codes = @(
        "AC.L3-3.1.2e",
        "AC.L3-3.1.3e",
        "AT.L3-3.2.1e",
        "AT.L3-3.2.2e",
        "CM.L3-3.4.1e",
        "CM.L3-3.4.2e",
        "CM.L3-3.4.3e",
        "IA.L3-3.5.1e",
        "IA.L3-3.5.3e",
        "IR.L3-3.6.1e",
        "IR.L3-3.6.2e",
        "PS.L3-3.9.2e",
        "RA.L3-3.11.1e",
        "RA.L3-3.11.2e",
        "RA.L3-3.11.3e",
        "RA.L3-3.11.4e",
        "RA.L3-3.11.5e",
        "RA.L3-3.11.6e",
        "RA.L3-3.11.7e",
        "CA.L3-3.12.1e",
        "SC.L3-3.13.4e",
        "SI.L3-3.14.1e",
        "SI.L3-3.14.3e",
        "SI.L3-3.14.6e"
    )

    $l3Start =
        $cmmcModelText.IndexOf(
            "(i) AC.L3-3.1.2e",
            [StringComparison]::Ordinal)

    $l3End =
        $cmmcModelText.IndexOf(
            "Roman numerals in parentheses",
            $l3Start,
            [StringComparison]::Ordinal)

    if ($l3Start -lt 0 -or
        $l3End -le $l3Start)
    {
        throw "Unable to isolate the CMMC Level 3 requirement table."
    }

    $level3Table =
        $cmmcModelText.Substring(
            $l3Start,
            $l3End - $l3Start)

    $level3Enhanced =
        New-Object System.Collections.ArrayList

    for (
        $index = 0;
        $index -lt $level3Codes.Count;
        $index++
    ) {
        $code =
            $level3Codes[$index]

        $nextCode =
            $null

        if ($index + 1 -lt $level3Codes.Count) {
            $nextCode =
                $level3Codes[
                    $index + 1
                ]
        }

        if ($nextCode) {
            $pattern =
                "\([ivxlcdm]+\)\s*" +
                [regex]::Escape($code) +
                "\s*(?<text>.*?)(?=\([ivxlcdm]+\)\s*" +
                [regex]::Escape($nextCode) +
                "\s*)"
        }
        else {
            $pattern =
                "\([ivxlcdm]+\)\s*" +
                [regex]::Escape($code) +
                "\s*(?<text>.*)$"
        }

        $itemMatch =
            [regex]::Match(
                $level3Table,
                $pattern,
                [System.Text.RegularExpressions.RegexOptions]::Singleline)

        if (-not $itemMatch.Success) {
            throw "Unable to extract CMMC Level 3 requirement '$code'."
        }

        $statement =
            Normalize-Text `
                (
                    $itemMatch.Groups[
                        "text"
                    ].Value `
                        -replace "^\s*\|\s*",
                            ""
                )

        $familyCode =
            $code.Substring(0, 2)

        if (-not $familyNameByCode.ContainsKey(
                $familyCode))
        {
            throw "Unknown CMMC Level 3 family '$familyCode'."
        }

        [void]$level3Enhanced.Add(
            [pscustomobject][ordered]@{
                logicalKey =
                    "nist-sp800-172-2021:$code"
                code =
                    $code
                familyCode =
                    $familyCode
                familyName =
                    $familyNameByCode[
                        $familyCode
                    ]
                title =
                    "Requirement $code"
                description =
                    $statement
                guidance =
                    $null
                sourceKind =
                    "Level3Enhanced"
                sourceReference =
                    "32 CFR 170.14(c)(4) $code"
                scoreBearing =
                    $true
                notMetDeduction =
                    1
                specialScoring =
                    $null
            })
    }

    if ($level3Enhanced.Count -ne 24) {
        throw "Expected 24 CMMC Level 3 enhanced requirements."
    }

    $level3Requirements =
        New-Object System.Collections.ArrayList

    foreach ($requirement in $level2Requirements) {
        [void]$level3Requirements.Add(
            [pscustomobject][ordered]@{
                logicalKey =
                    $requirement.logicalKey
                code =
                    $requirement.code
                familyCode =
                    $requirement.familyCode
                familyName =
                    $requirement.familyName
                title =
                    $requirement.title
                description =
                    $requirement.description
                guidance =
                    $requirement.guidance
                sourceKind =
                    "Level2Prerequisite"
                sourceReference =
                    $requirement.sourceReference
                scoreBearing =
                    $false
                notMetDeduction =
                    0
                specialScoring =
                    $requirement.specialScoring
            })
    }

    foreach ($requirement in $level3Enhanced) {
        [void]$level3Requirements.Add(
            $requirement)
    }

    if ($level3Requirements.Count -ne 134) {
        throw "Expected 134 cumulative CMMC Level 3 workspace requirements."
    }

    $sources = @(
        [pscustomobject][ordered]@{
            name =
                "32 CFR 170.14 CMMC model"
            role =
                "NormativeRegulatorySource"
            uri =
                $cmmcModelUri
            sha256 =
                Get-Sha256File $cmmcModelPath
        },
        [pscustomobject][ordered]@{
            name =
                "32 CFR 170.15 Level 1 mapping"
            role =
                "NormativeRegulatoryMapping"
            uri =
                $level1MappingUri
            sha256 =
                Get-Sha256File $level1MappingPath
        },
        [pscustomobject][ordered]@{
            name =
                "32 CFR 170.24 CMMC scoring"
            role =
                "NormativeRegulatorySource"
            uri =
                $cmmcScoringUri
            sha256 =
                Get-Sha256File $cmmcScoringPath
        },
        [pscustomobject][ordered]@{
            name =
                "48 CFR 52.204-21"
            role =
                "NormativeRequirementSource"
            uri =
                $farUri
            sha256 =
                Get-Sha256File $farPath
        },
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-171 Rev. 2 normative PDF"
            role =
                "NormativeRequirementSource"
            uri =
                $nist171PdfUri
            sha256 =
                Get-Sha256File $nist171PdfPath
        },
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-171 Rev. 2 requirements CSV"
            role =
                "StructuredImportSource"
            uri =
                $nist171CsvUri
            sha256 =
                Get-Sha256File $nist171CsvPath
        },
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-171A June 2018 normative PDF"
            role =
                "NormativeAssessmentProcedureSource"
            uri =
                $nist171AssessmentPdfUri
            sha256 =
                Get-Sha256File $nist171AssessmentPdfPath
        },
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-172 February 2021 normative PDF"
            role =
                "NormativeEnhancedRequirementSource"
            uri =
                $nist172PdfUri
            sha256 =
                Get-Sha256File $nist172PdfPath
        },
        [pscustomobject][ordered]@{
            name =
                "NIST SP 800-172A March 2022 normative PDF"
            role =
                "NormativeAssessmentProcedureSource"
            uri =
                $nist172AssessmentPdfUri
            sha256 =
                Get-Sha256File $nist172AssessmentPdfPath
        }
    )

    $frameworks = @(
        [pscustomobject][ordered]@{
            key = "arty:cmmc:l1"
            code = "CMMC-L1"
            name = "CMMC Level 1"
            description = "Authoritative CMMC Level 1 baseline using the 15 safeguarding requirements in 48 CFR 52.204-21(b)(1)."
            level = "Level 1"
            profile = "CMMC-32CFR170-V1"
            versionLabel = "32 CFR Part 170"
            revision = "CMMC-32CFR170-V1"
            scoring = [pscustomobject][ordered]@{
                name = "CMMC Level 1 binary result"
                method = "None"
                presetKey = $null
                initialScore = 0
                allowNegativeScores = $false
                minimumScore = $null
                maximumScore = $null
            }
            requirements = @($level1Requirements)
        },
        [pscustomobject][ordered]@{
            key = "arty:cmmc:l2-r2"
            code = "CMMC-L2-R2"
            name = "CMMC Level 2 - Rev. 2"
            description = "Authoritative CMMC Level 2 baseline using all 110 NIST SP 800-171 Rev. 2 security requirements and the current 32 CFR Part 170 scoring profile."
            level = "Level 2"
            profile = "CMMC-32CFR170-V1"
            versionLabel = "32 CFR Part 170"
            revision = "CMMC-32CFR170-V1"
            scoring = [pscustomobject][ordered]@{
                name = "CMMC Level 2 110-point score"
                method = "Additive"
                presetKey = "CMMC-L2-110"
                initialScore = 110
                allowNegativeScores = $true
                minimumScore = $null
                maximumScore = 110
            }
            requirements = @($level2Requirements)
        },
        [pscustomobject][ordered]@{
            key = "arty:cmmc:l3-r2"
            code = "CMMC-L3-R2"
            name = "CMMC Level 3 - Rev. 2"
            description = "Cumulative CMMC Level 3 workspace containing the 110 Level 2 prerequisite requirements and the 24 selected Level 3 enhanced requirements. The score profile applies only to the 24 Level 3 enhanced requirements."
            level = "Level 3"
            profile = "CMMC-32CFR170-V1"
            versionLabel = "32 CFR Part 170"
            revision = "CMMC-32CFR170-V1"
            scoring = [pscustomobject][ordered]@{
                name = "CMMC Level 3 24-enhanced-requirement score"
                method = "Additive"
                presetKey = "CMMC-L3-24"
                initialScore = 24
                allowNegativeScores = $false
                minimumScore = 0
                maximumScore = 24
            }
            requirements = @($level3Requirements)
        }
    )

    $catalogWithoutFingerprint =
        [ordered]@{
            schemaVersion = 1
            policyProfile = "CMMC-32CFR170-V1"
            snapshotDate = $snapshotDate
            sources = $sources
            frameworks = $frameworks
        }

    $canonical =
        $catalogWithoutFingerprint |
        ConvertTo-Json `
            -Depth 20 `
            -Compress

    $catalogFingerprint =
        Get-Sha256Text `
            -Text $canonical

    $catalog =
        [ordered]@{
            schemaVersion = 1
            policyProfile = "CMMC-32CFR170-V1"
            snapshotDate = $snapshotDate
            catalogFingerprint = $catalogFingerprint
            sources = $sources
            frameworks = $frameworks
        }

    $outputDirectory =
        [System.IO.Path]::GetDirectoryName(
            $outputPath)

    [System.IO.Directory]::CreateDirectory(
        $outputDirectory) |
        Out-Null

    [System.IO.File]::WriteAllText(
        $outputPath,
        (
            $catalog |
            ConvertTo-Json `
                -Depth 20
        ) + [Environment]::NewLine,
        $utf8NoBom)

    
    & (Join-Path $PSScriptRoot "Add-CmmcAssessmentObjectives.ps1") `
        -CatalogPath $outputPath `
        -SnapshotDate $snapshotDate

    [pscustomobject]@{
        Output = $outputPath
        PolicyProfile = "CMMC-32CFR170-V1"
        Level1Requirements = $level1Requirements.Count
        Level2Requirements = $level2Requirements.Count
        Level3WorkspaceRequirements = $level3Requirements.Count
        Level3EnhancedRequirements = $level3Enhanced.Count
        Level2FivePoint = $fiveCount
        Level2ThreePoint = $threeCount
        Level2OnePoint = $oneCount
        CatalogFingerprint = $catalogFingerprint
    }
}
finally {
    Remove-Item `
        -Path $workRoot `
        -Recurse `
        -Force `
        -ErrorAction SilentlyContinue
}