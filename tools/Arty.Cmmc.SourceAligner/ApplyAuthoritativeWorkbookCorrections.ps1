param(
    [Parameter(Mandatory = $true)]
    [string]$SourceWorkbook,

    [Parameter(Mandatory = $true)]
    [string]$ManifestPath,

    [Parameter(Mandatory = $true)]
    [string]$MismatchSummaryPath,

    [Parameter(Mandatory = $true)]
    [string]$OutputWorkbook,

    [Parameter(Mandatory = $true)]
    [string]$AuditPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Xml.Linq

$script:Utf8 =
    [System.Text.UTF8Encoding]::new(
        $false
    )

$script:MainNs =
    [System.Xml.Linq.XNamespace]::Get(
        'http://schemas.openxmlformats.org/spreadsheetml/2006/main'
    )

$script:OfficeRelNs =
    [System.Xml.Linq.XNamespace]::Get(
        'http://schemas.openxmlformats.org/officeDocument/2006/relationships'
    )

$script:PackageRelNs =
    [System.Xml.Linq.XNamespace]::Get(
        'http://schemas.openxmlformats.org/package/2006/relationships'
    )

$script:XmlNs =
    [System.Xml.Linq.XNamespace]::Get(
        'http://www.w3.org/XML/1998/namespace'
    )

function Get-FileSha256 {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path
    )

    return (
        Get-FileHash `
            -LiteralPath $Path `
            -Algorithm SHA256
    ).Hash.ToLowerInvariant()
}

function Get-TextSha256 {
    param(
        [AllowEmptyString()]
        [string]$Text
    )

    if ($null -eq $Text) {
        $Text = ''
    }

    $sha =
        [System.Security.Cryptography.SHA256]::Create()

    try {
        $bytes =
            [System.Text.Encoding]::UTF8.GetBytes(
                $Text
            )

        $hash =
            $sha.ComputeHash(
                $bytes
            )

        return (
            [System.BitConverter]::ToString(
                $hash
            )
        ).Replace(
            '-',
            ''
        ).ToLowerInvariant()
    }
    finally {
        $sha.Dispose()
    }
}

function Get-XlsxXml {
    param(
        [Parameter(Mandatory = $true)]
        [System.IO.Compression.ZipArchive]$Archive,

        [Parameter(Mandatory = $true)]
        [string]$EntryName
    )

    $entry =
        $Archive.GetEntry(
            $EntryName
        )

    if ($null -eq $entry) {
        throw "OOXML entry missing: $EntryName"
    }

    $stream =
        $entry.Open()

    try {
        $reader =
            [System.IO.StreamReader]::new(
                $stream,
                [System.Text.Encoding]::UTF8,
                $true,
                4096,
                $true
            )

        try {
            $text =
                $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }

        return [System.Xml.Linq.XDocument]::Parse(
            $text,
            [System.Xml.Linq.LoadOptions]::PreserveWhitespace
        )
    }
    finally {
        $stream.Dispose()
    }
}

function Save-XlsxXml {
    param(
        [Parameter(Mandatory = $true)]
        [System.IO.Compression.ZipArchive]$Archive,

        [Parameter(Mandatory = $true)]
        [string]$EntryName,

        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XDocument]$Document
    )

    $entry =
        $Archive.GetEntry(
            $EntryName
        )

    if ($null -eq $entry) {
        throw "OOXML entry missing during save: $EntryName"
    }

    $stream =
        $entry.Open()

    try {
        $stream.SetLength(
            0
        )

        $stream.Position =
            0

        $settings =
            [System.Xml.XmlWriterSettings]::new()

        $settings.Encoding =
            $script:Utf8

        $settings.Indent =
            $false

        $settings.OmitXmlDeclaration =
            $false

        $settings.CloseOutput =
            $false

        $writer =
            [System.Xml.XmlWriter]::Create(
                $stream,
                $settings
            )

        try {
            $Document.Save(
                $writer
            )

            $writer.Flush()
        }
        finally {
            $writer.Dispose()
        }
    }
    finally {
        $stream.Dispose()
    }
}

function Resolve-ZipTarget {
    param(
        [Parameter(Mandatory = $true)]
        [string]$BaseEntry,

        [Parameter(Mandatory = $true)]
        [string]$Target
    )

    if (
        [string]::IsNullOrWhiteSpace(
            $Target
        )
    ) {
        throw 'OOXML relationship target is empty.'
    }

    if ($Target.StartsWith('/')) {
        $candidate =
            $Target.TrimStart('/')
    }
    else {
        $baseDirectory =
            [System.IO.Path]::GetDirectoryName(
                $BaseEntry
            )

        if ($null -eq $baseDirectory) {
            $baseDirectory =
                ''
        }

        $baseDirectory =
            $baseDirectory.Replace(
                '\',
                '/'
            )

        if (
            [string]::IsNullOrWhiteSpace(
                $baseDirectory
            )
        ) {
            $candidate =
                $Target
        }
        else {
            $candidate =
                "$baseDirectory/$Target"
        }
    }

    $segments =
        $candidate.Replace(
            '\',
            '/'
        ).Split('/')

    $stack =
        [System.Collections.ArrayList]::new()

    foreach ($segment in $segments) {
        if (
            [string]::IsNullOrWhiteSpace(
                $segment
            ) -or
            $segment -eq '.'
        ) {
            continue
        }

        if ($segment -eq '..') {
            if ($stack.Count -eq 0) {
                throw "OOXML relationship escapes package root: $Target"
            }

            $stack.RemoveAt(
                $stack.Count - 1
            )

            continue
        }

        [void]$stack.Add(
            $segment
        )
    }

    return (
        $stack -join '/'
    )
}

function Get-SheetEntryMap {
    param(
        [Parameter(Mandatory = $true)]
        [System.IO.Compression.ZipArchive]$Archive
    )

    $workbookEntry =
        'xl/workbook.xml'

    $relationshipsEntry =
        'xl/_rels/workbook.xml.rels'

    $workbook =
        Get-XlsxXml `
            -Archive $Archive `
            -EntryName $workbookEntry

    $relationships =
        Get-XlsxXml `
            -Archive $Archive `
            -EntryName $relationshipsEntry

    $relationshipMap =
        @{}

    foreach (
        $relationship
        in @(
            $relationships.Root.Elements(
                $script:PackageRelNs.GetName(
                    'Relationship'
                )
            )
        )
    ) {
        $idAttribute =
            $relationship.Attribute(
                'Id'
            )

        $targetAttribute =
            $relationship.Attribute(
                'Target'
            )

        if (
            $null -eq $idAttribute -or
            $null -eq $targetAttribute
        ) {
            throw 'Workbook relationship is missing Id or Target.'
        }

        $id =
            $idAttribute.Value

        if (
            $relationshipMap.ContainsKey(
                $id
            )
        ) {
            throw "Duplicate workbook relationship Id: $id"
        }

        $relationshipMap[$id] =
            $targetAttribute.Value
    }

    $sheetsElement =
        $workbook.Root.Element(
            $script:MainNs.GetName(
                'sheets'
            )
        )

    if ($null -eq $sheetsElement) {
        throw 'Workbook sheets collection is missing.'
    }

    $sheetMap =
        @{}

    foreach (
        $sheet
        in @(
            $sheetsElement.Elements(
                $script:MainNs.GetName(
                    'sheet'
                )
            )
        )
    ) {
        $nameAttribute =
            $sheet.Attribute(
                'name'
            )

        $relationshipAttribute =
            $sheet.Attribute(
                $script:OfficeRelNs.GetName(
                    'id'
                )
            )

        if (
            $null -eq $nameAttribute -or
            $null -eq $relationshipAttribute
        ) {
            throw 'Workbook sheet entry is missing name or relationship identity.'
        }

        $sheetName =
            $nameAttribute.Value

        $relationshipId =
            $relationshipAttribute.Value

        if (
            -not $relationshipMap.ContainsKey(
                $relationshipId
            )
        ) {
            throw "Workbook sheet '$sheetName' references unknown relationship '$relationshipId'."
        }

        if (
            $sheetMap.ContainsKey(
                $sheetName
            )
        ) {
            throw "Duplicate workbook sheet name: $sheetName"
        }

        $sheetMap[$sheetName] =
            Resolve-ZipTarget `
                -BaseEntry $workbookEntry `
                -Target $relationshipMap[$relationshipId]
    }

    return $sheetMap
}

function Get-SharedStrings {
    param(
        [Parameter(Mandatory = $true)]
        [System.IO.Compression.ZipArchive]$Archive
    )

    $entry =
        $Archive.GetEntry(
            'xl/sharedStrings.xml'
        )

    if ($null -eq $entry) {
        return
    }

    $document =
        Get-XlsxXml `
            -Archive $Archive `
            -EntryName 'xl/sharedStrings.xml'

    foreach (
        $item
        in @(
            $document.Root.Elements(
                $script:MainNs.GetName(
                    'si'
                )
            )
        )
    ) {
        $parts =
            @(
                $item.Descendants(
                    $script:MainNs.GetName(
                        't'
                    )
                ) |
                ForEach-Object {
                    $_.Value
                }
            )

        Write-Output (
            $parts -join ''
        )
    }
}

function Get-ColumnLetters {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Reference
    )

    $match =
        [regex]::Match(
            $Reference,
            '^(?<column>[A-Z]+)[0-9]+$'
        )

    if (-not $match.Success) {
        throw "Invalid OOXML cell reference: $Reference"
    }

    return $match.Groups['column'].Value
}

function Get-ColumnIndex {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Column
    )

    $value =
        0

    foreach (
        $character
        in $Column.ToCharArray()
    ) {
        $numeric =
            ([int][char]$character) -
            ([int][char]'A') +
            1

        if (
            $numeric -lt 1 -or
            $numeric -gt 26
        ) {
            throw "Invalid spreadsheet column: $Column"
        }

        $value =
            ($value * 26) +
            $numeric
    }

    return $value
}

function Get-Cell {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XElement]$Row,

        [Parameter(Mandatory = $true)]
        [string]$Column,

        [switch]$AllowMissing
    )

    $rowAttribute =
        $Row.Attribute(
            'r'
        )

    if ($null -eq $rowAttribute) {
        throw 'Worksheet row is missing its row number.'
    }

    $reference =
        "$Column$($rowAttribute.Value)"

    foreach (
        $cell
        in @(
            $Row.Elements(
                $script:MainNs.GetName(
                    'c'
                )
            )
        )
    ) {
        $referenceAttribute =
            $cell.Attribute(
                'r'
            )

        if (
            $null -ne $referenceAttribute -and
            $referenceAttribute.Value -eq $reference
        ) {
            return $cell
        }
    }

    if ($AllowMissing) {
        return $null
    }

    throw "Required worksheet cell '$reference' is missing."
}

function Get-CellText {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XElement]$Cell,

        [Parameter(Mandatory = $true)]
        [object[]]$SharedStrings
    )

    $typeAttribute =
        $Cell.Attribute(
            't'
        )

    $cellType =
        ''

    if ($null -ne $typeAttribute) {
        $cellType =
            $typeAttribute.Value
    }

    if ($cellType -eq 's') {
        $valueElement =
            $Cell.Element(
                $script:MainNs.GetName(
                    'v'
                )
            )

        if ($null -eq $valueElement) {
            return ''
        }

        $index =
            0

        if (
            -not [int]::TryParse(
                $valueElement.Value,
                [ref]$index
            )
        ) {
            throw "Shared string index is invalid: $($valueElement.Value)"
        }

        if (
            $index -lt 0 -or
            $index -ge $SharedStrings.Count
        ) {
            throw "Shared string index is out of bounds: $index"
        }

        return [string]$SharedStrings[$index]
    }

    if ($cellType -eq 'inlineStr') {
        $parts =
            @(
                $Cell.Descendants(
                    $script:MainNs.GetName(
                        't'
                    )
                ) |
                ForEach-Object {
                    $_.Value
                }
            )

        return (
            $parts -join ''
        )
    }

    $value =
        $Cell.Element(
            $script:MainNs.GetName(
                'v'
            )
        )

    if ($null -eq $value) {
        return ''
    }

    return $value.Value
}

function New-OrGetCell {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XElement]$Row,

        [Parameter(Mandatory = $true)]
        [string]$Column
    )

    $existing =
        Get-Cell `
            -Row $Row `
            -Column $Column `
            -AllowMissing

    if ($null -ne $existing) {
        return $existing
    }

    $rowAttribute =
        $Row.Attribute(
            'r'
        )

    if ($null -eq $rowAttribute) {
        throw 'Cannot create cell for row without row number.'
    }

    $newReference =
        "$Column$($rowAttribute.Value)"

    $newColumnIndex =
        Get-ColumnIndex `
            -Column $Column

    $newCell =
        [System.Xml.Linq.XElement]::new(
            $script:MainNs.GetName(
                'c'
            )
        )

    $newCell.SetAttributeValue(
        'r',
        $newReference
    )

    $inserted =
        $false

    foreach (
        $existingCell
        in @(
            $Row.Elements(
                $script:MainNs.GetName(
                    'c'
                )
            )
        )
    ) {
        $referenceAttribute =
            $existingCell.Attribute(
                'r'
            )

        if ($null -eq $referenceAttribute) {
            continue
        }

        $existingColumn =
            Get-ColumnLetters `
                -Reference $referenceAttribute.Value

        $existingColumnIndex =
            Get-ColumnIndex `
                -Column $existingColumn

        if (
            $existingColumnIndex -gt
            $newColumnIndex
        ) {
            $existingCell.AddBeforeSelf(
                $newCell
            )

            $inserted =
                $true

            break
        }
    }

    if (-not $inserted) {
        $Row.Add(
            $newCell
        )
    }

    return $newCell
}

function Set-CellText {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XElement]$Row,

        [Parameter(Mandatory = $true)]
        [string]$Column,

        [AllowEmptyString()]
        [string]$Value
    )

    if ($null -eq $Value) {
        $Value =
            ''
    }

    $cell =
        New-OrGetCell `
            -Row $Row `
            -Column $Column

    $formula =
        $cell.Element(
            $script:MainNs.GetName(
                'f'
            )
        )

    if ($null -ne $formula) {
        $reference =
            $cell.Attribute(
                'r'
            )

        throw "Correction target '$($reference.Value)' unexpectedly contains a formula."
    }

    $cell.RemoveNodes()

    $cell.SetAttributeValue(
        't',
        'inlineStr'
    )

    $inline =
        [System.Xml.Linq.XElement]::new(
            $script:MainNs.GetName(
                'is'
            )
        )

    $textElement =
        [System.Xml.Linq.XElement]::new(
            $script:MainNs.GetName(
                't'
            )
        )

    $textElement.SetAttributeValue(
        $script:XmlNs.GetName(
            'space'
        ),
        'preserve'
    )

    $textElement.Value =
        $Value

    $inline.Add(
        $textElement
    )

    $cell.Add(
        $inline
    )
}

function Get-HeaderMap {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XDocument]$SheetDocument,

        [Parameter(Mandatory = $true)]
        [object[]]$SharedStrings,

        [Parameter(Mandatory = $true)]
        [string[]]$RequiredHeaders
    )

    $sheetData =
        $SheetDocument.Root.Element(
            $script:MainNs.GetName(
                'sheetData'
            )
        )

    if ($null -eq $sheetData) {
        throw 'Worksheet sheetData element is missing.'
    }

    $rows =
        @(
            $sheetData.Elements(
                $script:MainNs.GetName(
                    'row'
                )
            )
        )

    if ($rows.Count -eq 0) {
        throw 'Worksheet contains no rows.'
    }

    $headerRow =
        $rows[0]

    $rowNumber =
        $headerRow.Attribute(
            'r'
        )

    if (
        $null -eq $rowNumber -or
        $rowNumber.Value -ne '1'
    ) {
        throw 'Worksheet header must be row 1.'
    }

    $headers =
        @{}

    foreach (
        $cell
        in @(
            $headerRow.Elements(
                $script:MainNs.GetName(
                    'c'
                )
            )
        )
    ) {
        $reference =
            $cell.Attribute(
                'r'
            )

        if ($null -eq $reference) {
            throw 'Header cell is missing a cell reference.'
        }

        $header =
            (
                Get-CellText `
                    -Cell $cell `
                    -SharedStrings $SharedStrings
            ).Trim()

        if (
            [string]::IsNullOrWhiteSpace(
                $header
            )
        ) {
            continue
        }

        if (
            $headers.ContainsKey(
                $header
            )
        ) {
            throw "Duplicate worksheet header: $header"
        }

        $headers[$header] =
            Get-ColumnLetters `
                -Reference $reference.Value
    }

    foreach ($required in $RequiredHeaders) {
        if (
            -not $headers.ContainsKey(
                $required
            )
        ) {
            throw "Required worksheet header missing: $required"
        }
    }

    return $headers
}

function Get-RowMap {
    param(
        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XDocument]$SheetDocument,

        [Parameter(Mandatory = $true)]
        [object[]]$SharedStrings,

        [Parameter(Mandatory = $true)]
        [string]$IdColumn
    )

    $sheetData =
        $SheetDocument.Root.Element(
            $script:MainNs.GetName(
                'sheetData'
            )
        )

    if ($null -eq $sheetData) {
        throw 'Worksheet sheetData element is missing.'
    }

    $rows =
        @(
            $sheetData.Elements(
                $script:MainNs.GetName(
                    'row'
                )
            )
        )

    $map =
        @{}

    foreach ($row in $rows) {
        $rowNumberAttribute =
            $row.Attribute(
                'r'
            )

        if ($null -eq $rowNumberAttribute) {
            throw 'Worksheet contains a row without a row number.'
        }

        if ($rowNumberAttribute.Value -eq '1') {
            continue
        }

        $cell =
            Get-Cell `
                -Row $row `
                -Column $IdColumn `
                -AllowMissing

        if ($null -eq $cell) {
            continue
        }

        $id =
            (
                Get-CellText `
                    -Cell $cell `
                    -SharedStrings $SharedStrings
            ).Trim()

        if (
            [string]::IsNullOrWhiteSpace(
                $id
            )
        ) {
            continue
        }

        if (
            $map.ContainsKey(
                $id
            )
        ) {
            throw "Duplicate semantic workbook ID: $id"
        }

        $map[$id] =
            $row
    }

    return $map
}

function Get-UntouchedFingerprint {
    param(
        [Parameter(Mandatory = $true)]
        [hashtable]$Rows,

        [Parameter(Mandatory = $true)]
        [hashtable]$Headers,

        [Parameter(Mandatory = $true)]
        [string[]]$ExcludedHeaders,

        [Parameter(Mandatory = $true)]
        [object[]]$SharedStrings
    )

    $includedHeaders =
        @(
            $Headers.Keys |
            Where-Object {
                $ExcludedHeaders -notcontains $_
            } |
            Sort-Object
        )

    $builder =
        [System.Text.StringBuilder]::new()

    foreach (
        $id
        in @(
            $Rows.Keys |
            Sort-Object
        )
    ) {
        [void]$builder.Append(
            $id
        )

        foreach ($header in $includedHeaders) {
            $column =
                $Headers[$header]

            $cell =
                Get-Cell `
                    -Row $Rows[$id] `
                    -Column $column `
                    -AllowMissing

            $value =
                ''

            if ($null -ne $cell) {
                $value =
                    Get-CellText `
                        -Cell $cell `
                        -SharedStrings $SharedStrings
            }

            [void]$builder.Append(
                [char]31
            )

            [void]$builder.Append(
                $header
            )

            [void]$builder.Append(
                '='
            )

            [void]$builder.Append(
                $value
            )
        }

        [void]$builder.AppendLine()
    }

    return Get-TextSha256 `
        -Text $builder.ToString()
}

function Get-ColumnFingerprint {
    param(
        [Parameter(Mandatory = $true)]
        [hashtable]$Rows,

        [Parameter(Mandatory = $true)]
        [hashtable]$Headers,

        [Parameter(Mandatory = $true)]
        [string]$Header,

        [Parameter(Mandatory = $true)]
        [object[]]$SharedStrings
    )

    if (
        -not $Headers.ContainsKey(
            $Header
        )
    ) {
        throw "Fingerprint header missing: $Header"
    }

    $builder =
        [System.Text.StringBuilder]::new()

    $column =
        $Headers[$Header]

    foreach (
        $id
        in @(
            $Rows.Keys |
            Sort-Object
        )
    ) {
        $cell =
            Get-Cell `
                -Row $Rows[$id] `
                -Column $column `
                -AllowMissing

        $value =
            ''

        if ($null -ne $cell) {
            $value =
                Get-CellText `
                    -Cell $cell `
                    -SharedStrings $SharedStrings
        }

        [void]$builder.Append(
            $id
        )

        [void]$builder.Append(
            [char]31
        )

        [void]$builder.Append(
            $value
        )

        [void]$builder.AppendLine()
    }

    return Get-TextSha256 `
        -Text $builder.ToString()
}

function Format-PageRange {
    param(
        [Parameter(Mandatory = $true)]
        [int]$Start,

        [Parameter(Mandatory = $true)]
        [int]$End
    )

    if (
        $Start -lt 1 -or
        $End -lt $Start
    ) {
        throw "Invalid authoritative page range: $Start-$End"
    }

    return "$Start-$End"
}

function Apply-CellCorrection {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Worksheet,

        [Parameter(Mandatory = $true)]
        [System.Xml.Linq.XElement]$Row,

        [Parameter(Mandatory = $true)]
        [string]$Column,

        [Parameter(Mandatory = $true)]
        [string]$Id,

        [Parameter(Mandatory = $true)]
        [string]$Field,

        [AllowEmptyString()]
        [string]$NewValue,

        [Parameter(Mandatory = $true)]
        [object[]]$SharedStrings,

        [Parameter(Mandatory = $true)]
        [AllowEmptyCollection()]
        [System.Collections.ArrayList]$Audit
    )

    if ($null -eq $NewValue) {
        $NewValue =
            ''
    }

    $existingCell =
        Get-Cell `
            -Row $Row `
            -Column $Column `
            -AllowMissing

    $before =
        ''

    if ($null -ne $existingCell) {
        $before =
            Get-CellText `
                -Cell $existingCell `
                -SharedStrings $SharedStrings
    }

    if ($before -eq $NewValue) {
        throw "Mismatch inventory identifies '$Id' / '$Field' but workbook value already equals authoritative value."
    }

    Set-CellText `
        -Row $Row `
        -Column $Column `
        -Value $NewValue

    $updatedCell =
        Get-Cell `
            -Row $Row `
            -Column $Column

    $after =
        Get-CellText `
            -Cell $updatedCell `
            -SharedStrings $SharedStrings

    if ($after -ne $NewValue) {
        throw "Correction verification failed for '$Id' / '$Field'."
    }

    $record =
        [pscustomobject]@{
            Worksheet =
                $Worksheet

            Id =
                $Id

            Field =
                $Field

            BeforeLength =
                $before.Length

            AfterLength =
                $after.Length

            BeforeSha256 =
                Get-TextSha256 `
                    -Text $before

            AfterSha256 =
                Get-TextSha256 `
                    -Text $after
        }

    [void]$Audit.Add(
        $record
    )
}

foreach ($requiredPath in @(
    $SourceWorkbook,
    $ManifestPath,
    $MismatchSummaryPath
)) {
    if (
        -not (
            Test-Path `
                -LiteralPath $requiredPath `
                -PathType Leaf
        )
    ) {
        throw "Required correction input missing: $requiredPath"
    }
}

$sourceFullPath =
    [System.IO.Path]::GetFullPath(
        $SourceWorkbook
    )

$outputFullPath =
    [System.IO.Path]::GetFullPath(
        $OutputWorkbook
    )

if (
    [string]::Equals(
        $sourceFullPath,
        $outputFullPath,
        [System.StringComparison]::OrdinalIgnoreCase
    )
) {
    throw 'Corrected workbook output must not overwrite the staged source workbook.'
}

$expectedSourceHash =
    '00ba95c6850cea1e62b51c7256dcaef45dae2ab9e53d56f47ae5c1bf53d287aa'

$expectedGuideHash =
    '0dcaba1626a0d23893981d74dd3f0f2338fff54cece67d81bc811ce76392d867'

$sourceHashBefore =
    Get-FileSha256 `
        -Path $SourceWorkbook

if ($sourceHashBefore -ne $expectedSourceHash) {
    throw "Staged workbook hash mismatch. Expected=$expectedSourceHash Actual=$sourceHashBefore"
}

$manifestHash =
    Get-FileSha256 `
        -Path $ManifestPath

$summaryHash =
    Get-FileSha256 `
        -Path $MismatchSummaryPath

$manifest =
    (
        [System.IO.File]::ReadAllText(
            $ManifestPath
        )
    ) |
    ConvertFrom-Json

$manifestGuideHash =
    ([string]$manifest.sourceSha256).ToLowerInvariant()

if ($manifestGuideHash -ne $expectedGuideHash) {
    throw "Authoritative manifest guide hash mismatch. Expected=$expectedGuideHash Actual=$manifestGuideHash"
}

$manifestControls =
    @(
        $manifest.controls
    )

if ($manifestControls.Count -ne 110) {
    throw "Authoritative manifest must contain 110 Controls; found $($manifestControls.Count)."
}

$controlMap =
    @{}

$objectiveMap =
    @{}

foreach ($control in $manifestControls) {
    $controlId =
        ([string]$control.fullControlId).Trim()

    if (
        [string]::IsNullOrWhiteSpace(
            $controlId
        )
    ) {
        throw 'Authoritative manifest contains a Control without FullControlId.'
    }

    if (
        $controlMap.ContainsKey(
            $controlId
        )
    ) {
        throw "Duplicate authoritative FullControlId: $controlId"
    }

    $controlMap[$controlId] =
        $control

    foreach (
        $objective
        in @(
            $control.objectives
        )
    ) {
        $objectiveId =
            ([string]$objective.fullObjectiveId).Trim()

        if (
            [string]::IsNullOrWhiteSpace(
                $objectiveId
            )
        ) {
            throw "Control '$controlId' contains an Objective without FullObjectiveId."
        }

        if (
            $objectiveMap.ContainsKey(
                $objectiveId
            )
        ) {
            throw "Duplicate authoritative FullObjectiveId: $objectiveId"
        }

        $objectiveMap[$objectiveId] =
            $objective
    }
}

if ($objectiveMap.Count -ne 320) {
    throw "Authoritative manifest must contain 320 Objectives; found $($objectiveMap.Count)."
}

$expectedMismatchCounts =
    [ordered]@{
        'cmmc.source.further_discussion_mismatch' =
            110

        'cmmc.source.further_discussion_pages_mismatch' =
            67

        'cmmc.source.objective_page_mismatch' =
            53

        'cmmc.source.discussion_page_mismatch' =
            53

        'cmmc.source.discussion_mismatch' =
            53

        'cmmc.source.control_pages_mismatch' =
            53

        'cmmc.source.official_objective_text_mismatch' =
            42
    }

$summaryText =
    [System.IO.File]::ReadAllText(
        $MismatchSummaryPath
    )

$statusMatch =
    [regex]::Match(
        $summaryText,
        '(?m)^Status:\s*(?<value>[^\r\n]+)\r?$'
    )

$errorMatch =
    [regex]::Match(
        $summaryText,
        '(?m)^Errors:\s*(?<value>\d+)\r?$'
    )

$warningMatch =
    [regex]::Match(
        $summaryText,
        '(?m)^Warnings:\s*(?<value>\d+)\r?$'
    )

if (
    -not $statusMatch.Success -or
    -not $errorMatch.Success -or
    -not $warningMatch.Success
) {
    throw 'Mismatch summary header is incomplete.'
}

$summaryStatus =
    $statusMatch.Groups['value'].Value.Trim()

$summaryErrors =
    [int]$errorMatch.Groups['value'].Value

$summaryWarnings =
    [int]$warningMatch.Groups['value'].Value

if ($summaryStatus -ne 'REQUIRES REVIEW') {
    throw "Unexpected mismatch summary status: $summaryStatus"
}

if ($summaryErrors -ne 431) {
    throw "Expected 431 authoritative mismatches; found $summaryErrors."
}

if ($summaryWarnings -ne 0) {
    throw "Expected 0 authoritative warnings; found $summaryWarnings."
}

$mismatchSets =
    @{}

foreach ($code in $expectedMismatchCounts.Keys) {
    $mismatchSets[$code] =
        @{}
}

$currentCode =
    $null

foreach (
    $line
    in [System.IO.File]::ReadAllLines(
        $MismatchSummaryPath
    )
) {
    $headingMatch =
        [regex]::Match(
            $line,
            '^\[(?<code>cmmc\.source\.[^\]]+)\]$'
        )

    if ($headingMatch.Success) {
        $candidateCode =
            $headingMatch.Groups['code'].Value

        if (
            -not $expectedMismatchCounts.Contains(
                $candidateCode
            )
        ) {
            throw "Unexpected mismatch category: $candidateCode"
        }

        $currentCode =
            $candidateCode

        continue
    }

    if ($line -match '^===') {
        $currentCode =
            $null

        continue
    }

    if ($null -eq $currentCode) {
        continue
    }

    $trimmed =
        $line.Trim()

    if (
        [string]::IsNullOrWhiteSpace(
            $trimmed
        )
    ) {
        continue
    }

    if (
        $trimmed -cnotmatch
        '^[A-Z]{2}\.L2-\d+\.\d+\.\d+(?:\[[a-z]\])?$'
    ) {
        throw "Unexpected semantic ID in '$currentCode': $trimmed"
    }

    if (
        $mismatchSets[$currentCode].ContainsKey(
            $trimmed
        )
    ) {
        throw "Duplicate semantic ID '$trimmed' in mismatch category '$currentCode'."
    }

    $mismatchSets[$currentCode][$trimmed] =
        $true
}

foreach ($code in $expectedMismatchCounts.Keys) {
    $actualCount =
        $mismatchSets[$code].Count

    $expectedCount =
        $expectedMismatchCounts[$code]

    if ($actualCount -ne $expectedCount) {
        throw "Mismatch category '$code' expected $expectedCount IDs; found $actualCount."
    }
}

foreach ($code in $expectedMismatchCounts.Keys) {
    foreach ($id in $mismatchSets[$code].Keys) {
        if (
            $code -eq
            'cmmc.source.official_objective_text_mismatch'
        ) {
            if (
                -not $objectiveMap.ContainsKey(
                    $id
                )
            ) {
                throw "Mismatch Objective '$id' does not exist in authoritative manifest."
            }

            continue
        }

        if (
            -not $controlMap.ContainsKey(
                $id
            )
        ) {
            throw "Mismatch Control '$id' does not exist in authoritative manifest."
        }
    }
}

if (Test-Path -LiteralPath $OutputWorkbook) {
    Remove-Item `
        -LiteralPath $OutputWorkbook `
        -Force
}

if (Test-Path -LiteralPath $AuditPath) {
    Remove-Item `
        -LiteralPath $AuditPath `
        -Force
}

Copy-Item `
    -LiteralPath $SourceWorkbook `
    -Destination $OutputWorkbook

$archive =
    [System.IO.Compression.ZipFile]::Open(
        $OutputWorkbook,
        [System.IO.Compression.ZipArchiveMode]::Update
    )

$audit =
    [System.Collections.ArrayList]::new()

$controlUntouchedBefore =
    $null

$objectiveUntouchedBefore =
    $null

$scoringBefore =
    $null

$controlUntouchedAfter =
    $null

$objectiveUntouchedAfter =
    $null

$scoringAfter =
    $null

try {
    $sheetMap =
        Get-SheetEntryMap `
            -Archive $archive

    foreach ($sheetName in @(
        'Controls',
        'Objectives'
    )) {
        if (
            -not $sheetMap.ContainsKey(
                $sheetName
            )
        ) {
            throw "Required worksheet missing: $sheetName"
        }
    }

    $sharedStrings =
        @(
            Get-SharedStrings `
                -Archive $archive
        )

    $controlEntry =
        $sheetMap['Controls']

    $objectiveEntry =
        $sheetMap['Objectives']

    $controlDocument =
        Get-XlsxXml `
            -Archive $archive `
            -EntryName $controlEntry

    $objectiveDocument =
        Get-XlsxXml `
            -Archive $archive `
            -EntryName $objectiveEntry

    $controlHeaders =
        Get-HeaderMap `
            -SheetDocument $controlDocument `
            -SharedStrings $sharedStrings `
            -RequiredHeaders @(
                'Full Control ID',
                'Control Statement / Requirement',
                'Points',
                'Discussion',
                'Further Discussion',
                'Official Guide Control Page(s)',
                'Official Objective Page',
                'Official Discussion Page',
                'Official Further Discussion Page(s)'
            )

    $objectiveHeaders =
        Get-HeaderMap `
            -SheetDocument $objectiveDocument `
            -SharedStrings $sharedStrings `
            -RequiredHeaders @(
                'Full Objective ID',
                'Objective Statement',
                'Official Objective Text'
            )

    $controlRows =
        Get-RowMap `
            -SheetDocument $controlDocument `
            -SharedStrings $sharedStrings `
            -IdColumn $controlHeaders['Full Control ID']

    $objectiveRows =
        Get-RowMap `
            -SheetDocument $objectiveDocument `
            -SharedStrings $sharedStrings `
            -IdColumn $objectiveHeaders['Full Objective ID']

    if ($controlRows.Count -ne 110) {
        throw "Controls worksheet must contain 110 semantic IDs; found $($controlRows.Count)."
    }

    if ($objectiveRows.Count -ne 320) {
        throw "Objectives worksheet must contain 320 semantic IDs; found $($objectiveRows.Count)."
    }

    foreach ($id in $controlMap.Keys) {
        if (
            -not $controlRows.ContainsKey(
                $id
            )
        ) {
            throw "Workbook is missing authoritative Control '$id'."
        }
    }

    foreach ($id in $controlRows.Keys) {
        if (
            -not $controlMap.ContainsKey(
                $id
            )
        ) {
            throw "Workbook contains unknown Control '$id'."
        }
    }

    foreach ($id in $objectiveMap.Keys) {
        if (
            -not $objectiveRows.ContainsKey(
                $id
            )
        ) {
            throw "Workbook is missing authoritative Objective '$id'."
        }
    }

    foreach ($id in $objectiveRows.Keys) {
        if (
            -not $objectiveMap.ContainsKey(
                $id
            )
        ) {
            throw "Workbook contains unknown Objective '$id'."
        }
    }

    $controlExcludedHeaders =
        @(
            'Discussion',
            'Further Discussion',
            'Official Guide Control Page(s)',
            'Official Objective Page',
            'Official Discussion Page',
            'Official Further Discussion Page(s)'
        )

    $objectiveExcludedHeaders =
        @(
            'Official Objective Text'
        )

    $controlUntouchedBefore =
        Get-UntouchedFingerprint `
            -Rows $controlRows `
            -Headers $controlHeaders `
            -ExcludedHeaders $controlExcludedHeaders `
            -SharedStrings $sharedStrings

    $objectiveUntouchedBefore =
        Get-UntouchedFingerprint `
            -Rows $objectiveRows `
            -Headers $objectiveHeaders `
            -ExcludedHeaders $objectiveExcludedHeaders `
            -SharedStrings $sharedStrings

    $scoringBefore =
        Get-ColumnFingerprint `
            -Rows $controlRows `
            -Headers $controlHeaders `
            -Header 'Points' `
            -SharedStrings $sharedStrings

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.discussion_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        Apply-CellCorrection `
            -Worksheet 'Controls' `
            -Row $controlRows[$id] `
            -Column $controlHeaders['Discussion'] `
            -Id $id `
            -Field 'Discussion' `
            -NewValue ([string]$controlMap[$id].discussion) `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.further_discussion_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        Apply-CellCorrection `
            -Worksheet 'Controls' `
            -Row $controlRows[$id] `
            -Column $controlHeaders['Further Discussion'] `
            -Id $id `
            -Field 'Further Discussion' `
            -NewValue ([string]$controlMap[$id].furtherDiscussion) `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.control_pages_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        $authoritative =
            $controlMap[$id]

        $newValue =
            Format-PageRange `
                -Start ([int]$authoritative.startGuidePage) `
                -End ([int]$authoritative.endGuidePage)

        Apply-CellCorrection `
            -Worksheet 'Controls' `
            -Row $controlRows[$id] `
            -Column $controlHeaders['Official Guide Control Page(s)'] `
            -Id $id `
            -Field 'Official Guide Control Page(s)' `
            -NewValue $newValue `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.objective_page_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        $newValue =
            [string]$controlMap[$id].objectiveGuidePage

        Apply-CellCorrection `
            -Worksheet 'Controls' `
            -Row $controlRows[$id] `
            -Column $controlHeaders['Official Objective Page'] `
            -Id $id `
            -Field 'Official Objective Page' `
            -NewValue $newValue `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.discussion_page_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        $newValue =
            [string]$controlMap[$id].discussionGuidePage

        Apply-CellCorrection `
            -Worksheet 'Controls' `
            -Row $controlRows[$id] `
            -Column $controlHeaders['Official Discussion Page'] `
            -Id $id `
            -Field 'Official Discussion Page' `
            -NewValue $newValue `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.further_discussion_pages_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        $authoritative =
            $controlMap[$id]

        $newValue =
            Format-PageRange `
                -Start ([int]$authoritative.furtherDiscussionStartGuidePage) `
                -End ([int]$authoritative.furtherDiscussionEndGuidePage)

        Apply-CellCorrection `
            -Worksheet 'Controls' `
            -Row $controlRows[$id] `
            -Column $controlHeaders['Official Further Discussion Page(s)'] `
            -Id $id `
            -Field 'Official Further Discussion Page(s)' `
            -NewValue $newValue `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    foreach (
        $id
        in @(
            $mismatchSets[
                'cmmc.source.official_objective_text_mismatch'
            ].Keys |
            Sort-Object
        )
    ) {
        Apply-CellCorrection `
            -Worksheet 'Objectives' `
            -Row $objectiveRows[$id] `
            -Column $objectiveHeaders['Official Objective Text'] `
            -Id $id `
            -Field 'Official Objective Text' `
            -NewValue ([string]$objectiveMap[$id].objectiveText) `
            -SharedStrings $sharedStrings `
            -Audit $audit
    }

    if ($audit.Count -ne 431) {
        throw "Expected exactly 431 cell corrections; applied $($audit.Count)."
    }

    $controlUntouchedAfter =
        Get-UntouchedFingerprint `
            -Rows $controlRows `
            -Headers $controlHeaders `
            -ExcludedHeaders $controlExcludedHeaders `
            -SharedStrings $sharedStrings

    $objectiveUntouchedAfter =
        Get-UntouchedFingerprint `
            -Rows $objectiveRows `
            -Headers $objectiveHeaders `
            -ExcludedHeaders $objectiveExcludedHeaders `
            -SharedStrings $sharedStrings

    $scoringAfter =
        Get-ColumnFingerprint `
            -Rows $controlRows `
            -Headers $controlHeaders `
            -Header 'Points' `
            -SharedStrings $sharedStrings

    if (
        $controlUntouchedBefore -ne
        $controlUntouchedAfter
    ) {
        throw 'An untargeted Controls worksheet value changed during correction.'
    }

    if (
        $objectiveUntouchedBefore -ne
        $objectiveUntouchedAfter
    ) {
        throw 'An untargeted Objectives worksheet value changed during correction.'
    }

    if ($scoringBefore -ne $scoringAfter) {
        throw 'CMMC scoring values changed during Step 238C correction.'
    }

    Save-XlsxXml `
        -Archive $archive `
        -EntryName $controlEntry `
        -Document $controlDocument

    Save-XlsxXml `
        -Archive $archive `
        -EntryName $objectiveEntry `
        -Document $objectiveDocument
}
finally {
    $archive.Dispose()
}

$sourceHashAfter =
    Get-FileSha256 `
        -Path $SourceWorkbook

if ($sourceHashAfter -ne $sourceHashBefore) {
    throw 'The staged source workbook was modified unexpectedly.'
}

$outputHash =
    Get-FileSha256 `
        -Path $OutputWorkbook

$fieldCounts =
    [ordered]@{}

foreach ($code in $expectedMismatchCounts.Keys) {
    $fieldCounts[$code] =
        $expectedMismatchCounts[$code]
}

$auditPayload =
    [ordered]@{
        step =
            '238C.3D'

        generatedAtUtc =
            [DateTime]::UtcNow.ToString(
                'o'
            )

        sourceWorkbook =
            [System.IO.Path]::GetFullPath(
                $SourceWorkbook
            )

        sourceWorkbookSha256 =
            $sourceHashBefore

        outputWorkbook =
            [System.IO.Path]::GetFullPath(
                $OutputWorkbook
            )

        outputWorkbookSha256 =
            $outputHash

        manifest =
            [System.IO.Path]::GetFullPath(
                $ManifestPath
            )

        manifestSha256 =
            $manifestHash

        authoritativeGuideSha256 =
            $manifestGuideHash

        mismatchSummary =
            [System.IO.Path]::GetFullPath(
                $MismatchSummaryPath
            )

        mismatchSummarySha256 =
            $summaryHash

        controls =
            $controlMap.Count

        objectives =
            $objectiveMap.Count

        mismatchErrors =
            $summaryErrors

        mismatchWarnings =
            $summaryWarnings

        appliedCellCorrections =
            $audit.Count

        fieldCounts =
            $fieldCounts

        scoringFingerprintBefore =
            $scoringBefore

        scoringFingerprintAfter =
            $scoringAfter

        untouchedControlFingerprintBefore =
            $controlUntouchedBefore

        untouchedControlFingerprintAfter =
            $controlUntouchedAfter

        untouchedObjectiveFingerprintBefore =
            $objectiveUntouchedBefore

        untouchedObjectiveFingerprintAfter =
            $objectiveUntouchedAfter

        corrections =
            @(
                $audit
            )
    }

$auditJson =
    $auditPayload |
    ConvertTo-Json `
        -Depth 8

[System.IO.File]::WriteAllText(
    $AuditPath,
    $auditJson,
    $script:Utf8
)

Write-Output 'STEP238C3D_SOURCE_HASH_VERIFIED'
Write-Output 'STEP238C3D_GUIDE_HASH_VERIFIED'
Write-Output 'STEP238C3D_MISMATCH_ERROR_COUNT=431'
Write-Output 'STEP238C3D_MISMATCH_WARNING_COUNT=0'
Write-Output 'STEP238C3D_CONTROL_ROWS_VERIFIED=110'
Write-Output 'STEP238C3D_OBJECTIVE_ROWS_VERIFIED=320'
Write-Output "STEP238C3D_APPLIED_CELL_CORRECTIONS=$($audit.Count)"
Write-Output 'STEP238C3D_UNTOUCHED_CONTROL_FIELDS_PRESERVED'
Write-Output 'STEP238C3D_UNTOUCHED_OBJECTIVE_FIELDS_PRESERVED'
Write-Output 'STEP238C3D_SCORING_UNCHANGED'
Write-Output "STEP238C3D_SOURCE_SHA256=$sourceHashBefore"
Write-Output "STEP238C3D_OUTPUT_SHA256=$outputHash"
Write-Output "STEP238C3D_OUTPUT=$OutputWorkbook"
Write-Output "STEP238C3D_AUDIT=$AuditPath"
Write-Output 'STEP238C3D_NO_DATABASE_MUTATION'
Write-Output 'STEP238C3D_NO_FRAMEWORK_ACTIVATION'