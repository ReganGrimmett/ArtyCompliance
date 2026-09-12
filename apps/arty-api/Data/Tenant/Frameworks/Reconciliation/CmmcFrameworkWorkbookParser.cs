using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class CmmcFrameworkWorkbookParser
{
    private const long MaximumCompressedBytes =
        25L * 1024L * 1024L;

    private const long MaximumExpandedBytes =
        100L * 1024L * 1024L;

    private const long MaximumSingleXmlBytes =
        32L * 1024L * 1024L;

    private const int MaximumArchiveEntries =
        512;

    private const int MaximumRowsPerSheet =
        10_000;

    private const int MaximumCellsPerSheet =
        250_000;

    private const int MaximumColumns =
        128;

    private static readonly XNamespace SpreadsheetNamespace =
        "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static readonly XNamespace OfficeRelationshipNamespace =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private static readonly XNamespace PackageRelationshipNamespace =
        "http://schemas.openxmlformats.org/package/2006/relationships";

    public static CmmcFrameworkWorkbook Parse(
        string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            path);

        using var stream =
            File.OpenRead(
                path);

        return Parse(
            stream,
            path);
    }

    public static CmmcFrameworkWorkbook Parse(
        Stream source,
        string sourceName = "workbook.xlsx")
    {
        ArgumentNullException.ThrowIfNull(
            source);

        using var buffer =
            new MemoryStream();

        CopyBounded(
            source,
            buffer,
            MaximumCompressedBytes);

        if (buffer.Length == 0)
        {
            throw ImportError(
                "cmmc.workbook.empty",
                "The supplied CMMC workbook is empty.");
        }

        buffer.Position = 0;

        string sha256;

        using (
            var sha =
                SHA256.Create())
        {
            sha256 =
                Convert
                    .ToHexString(
                        sha.ComputeHash(
                            buffer))
                    .ToLowerInvariant();
        }

        buffer.Position = 0;

        try
        {
            using var archive =
                new ZipArchive(
                    buffer,
                    ZipArchiveMode.Read,
                    leaveOpen:
                        true);

            ValidateArchive(
                archive);

            var sharedStrings =
                LoadSharedStrings(
                    archive);

            var sheets =
                LoadWorksheets(
                    archive,
                    sharedStrings);

            EnsureRequiredSheets(
                sheets.Keys);

            return new CmmcFrameworkWorkbook(
                ParseMetadata(
                    sheets["Framework"]),
                ParseDomains(
                    sheets["Domains"]),
                ParseControls(
                    sheets["Controls"]),
                ParseObjectives(
                    sheets["Objectives"]),
                ParseAssociations(
                    sheets["Associations"]),
                ParseDeclaredValidation(
                    sheets["Import_Validation"]),
                ParseSourceProvenance(
                    sheets["Source_Provenance"]),
                sha256,
                sheets.Keys
                    .OrderBy(
                        x => x,
                        StringComparer.Ordinal)
                    .ToArray());
        }
        catch (CmmcWorkbookImportException)
        {
            throw;
        }
        catch (InvalidDataException exception)
        {
            throw new CmmcWorkbookImportException(
                "cmmc.workbook.invalid_ooxml",
                $"The supplied file '{sourceName}' is not a valid OOXML workbook: {exception.Message}");
        }
        catch (XmlException exception)
        {
            throw new CmmcWorkbookImportException(
                "cmmc.workbook.invalid_xml",
                $"The supplied file '{sourceName}' contains invalid OOXML: {exception.Message}");
        }
    }

    private static void CopyBounded(
        Stream source,
        Stream target,
        long maximumBytes)
    {
        var buffer =
            new byte[81920];

        long total =
            0;

        while (true)
        {
            var read =
                source.Read(
                    buffer,
                    0,
                    buffer.Length);

            if (read == 0)
            {
                return;
            }

            total +=
                read;

            if (total > maximumBytes)
            {
                throw ImportError(
                    "cmmc.workbook.too_large",
                    $"The CMMC workbook exceeds the {maximumBytes} byte import limit.");
            }

            target.Write(
                buffer,
                0,
                read);
        }
    }

    private static void ValidateArchive(
        ZipArchive archive)
    {
        if (
            archive.Entries.Count >
            MaximumArchiveEntries)
        {
            throw ImportError(
                "cmmc.workbook.archive_entry_limit",
                "The CMMC workbook contains too many OOXML package entries.");
        }

        long expandedBytes =
            0;

        var seen =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var entry in archive.Entries)
        {
            var name =
                entry.FullName
                    .Replace(
                        '\\',
                        '/');

            if (
                !seen.Add(
                    name))
            {
                throw ImportError(
                    "cmmc.workbook.duplicate_package_entry",
                    $"The OOXML package contains duplicate entry '{name}'.");
            }

            if (
                name
                    .Split(
                        '/',
                        StringSplitOptions
                            .RemoveEmptyEntries)
                    .Any(
                        x =>
                            string.Equals(
                                x,
                                "..",
                                StringComparison.Ordinal)))
            {
                throw ImportError(
                    "cmmc.workbook.invalid_package_path",
                    $"The OOXML package entry '{name}' contains an invalid path.");
            }

            expandedBytes +=
                entry.Length;

            if (
                entry.Length >
                    MaximumSingleXmlBytes &&
                name.EndsWith(
                    ".xml",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw ImportError(
                    "cmmc.workbook.xml_entry_too_large",
                    $"The OOXML package entry '{name}' exceeds the XML size limit.");
            }

            if (
                expandedBytes >
                MaximumExpandedBytes)
            {
                throw ImportError(
                    "cmmc.workbook.expanded_size_limit",
                    "The expanded OOXML workbook exceeds the import safety limit.");
            }

            if (
                name.EndsWith(
                    "vbaProject.bin",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "/macrosheets/",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "/intlmacrosheets/",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "/externalLinks/",
                    StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(
                    "connections.xml",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw ImportError(
                    "cmmc.workbook.active_or_external_content_denied",
                    $"The CMMC workbook contains unsupported active or external content '{name}'.");
            }
        }
    }

    private static IReadOnlyList<string>
        LoadSharedStrings(
            ZipArchive archive)
    {
        var entry =
            GetEntry(
                archive,
                "xl/sharedStrings.xml");

        if (entry is null)
        {
            return Array.Empty<string>();
        }

        var document =
            ReadXml(
                entry);

        return document
            .Descendants(
                SpreadsheetNamespace +
                "si")
            .Select(
                item =>
                    string.Concat(
                        item.Descendants(
                                SpreadsheetNamespace +
                                "t")
                            .Select(
                                x =>
                                    x.Value)))
            .ToArray();
    }

    private static Dictionary<string, Worksheet>
        LoadWorksheets(
            ZipArchive archive,
            IReadOnlyList<string> sharedStrings)
    {
        var workbookEntry =
            GetRequiredEntry(
                archive,
                "xl/workbook.xml");

        var relationshipsEntry =
            GetRequiredEntry(
                archive,
                "xl/_rels/workbook.xml.rels");

        var workbook =
            ReadXml(
                workbookEntry);

        var relationships =
            ReadXml(
                relationshipsEntry);

        var relationshipTargets =
            relationships
                .Descendants(
                    PackageRelationshipNamespace +
                    "Relationship")
                .ToDictionary(
                    x =>
                        RequiredAttribute(
                            x,
                            "Id"),
                    x =>
                    {
                        var targetMode =
                            (string?)x.Attribute(
                                "TargetMode");

                        if (
                            string.Equals(
                                targetMode,
                                "External",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            throw ImportError(
                                "cmmc.workbook.external_relationship_denied",
                                "External OOXML workbook relationships are not permitted.");
                        }

                        return RequiredAttribute(
                            x,
                            "Target");
                    },
                    StringComparer.Ordinal);

        var result =
            new Dictionary<string, Worksheet>(
                StringComparer.Ordinal);

        foreach (
            var sheet
            in workbook.Descendants(
                SpreadsheetNamespace +
                "sheet"))
        {
            var name =
                RequiredAttribute(
                    sheet,
                    "name");

            var relationshipId =
                (string?)sheet.Attribute(
                    OfficeRelationshipNamespace +
                    "id")
                ?? throw ImportError(
                    "cmmc.workbook.sheet_relationship_missing",
                    $"Worksheet '{name}' does not contain a relationship identifier.");

            if (
                !relationshipTargets.TryGetValue(
                    relationshipId,
                    out var target))
            {
                throw ImportError(
                    "cmmc.workbook.sheet_relationship_invalid",
                    $"Worksheet '{name}' references an unknown OOXML relationship.");
            }

            var normalizedTarget =
                NormalizeZipPath(
                    "xl",
                    target);

            var worksheetEntry =
                GetRequiredEntry(
                    archive,
                    normalizedTarget);

            var worksheetDocument =
                ReadXml(
                    worksheetEntry);

            var worksheet =
                ReadWorksheet(
                    name,
                    worksheetDocument,
                    sharedStrings);

            if (
                !result.TryAdd(
                    name,
                    worksheet))
            {
                throw ImportError(
                    "cmmc.workbook.duplicate_sheet",
                    $"The CMMC workbook contains duplicate worksheet '{name}'.");
            }
        }

        return result;
    }

    private static Worksheet ReadWorksheet(
        string name,
        XDocument document,
        IReadOnlyList<string> sharedStrings)
    {
        var rows =
            new List<
                IReadOnlyDictionary<int, string>>();

        var cellCount =
            0;

        foreach (
            var row
            in document.Descendants(
                SpreadsheetNamespace +
                "row"))
        {
            if (
                rows.Count >=
                MaximumRowsPerSheet)
            {
                throw ImportError(
                    "cmmc.workbook.row_limit",
                    $"Worksheet '{name}' exceeds the row limit.");
            }

            var values =
                new Dictionary<int, string>();

            foreach (
                var cell
                in row.Elements(
                    SpreadsheetNamespace +
                    "c"))
            {
                cellCount++;

                if (
                    cellCount >
                    MaximumCellsPerSheet)
                {
                    throw ImportError(
                        "cmmc.workbook.cell_limit",
                        $"Worksheet '{name}' exceeds the cell limit.");
                }

                var formula =
                    cell.Element(
                        SpreadsheetNamespace +
                        "f");

                if (formula is not null)
                {
                    if (
                        !string.Equals(
                            name,
                            "Import_Validation",
                            StringComparison.Ordinal))
                    {
                        throw ImportError(
                            "cmmc.workbook.formula_denied",
                            $"Worksheet '{name}' contains a formula. Formulas are permitted only in Import_Validation and are never executed by Arty.");
                    }

                    var cachedValue =
                        cell.Element(
                            SpreadsheetNamespace +
                            "v");

                    if (
                        cachedValue is null ||
                        string.IsNullOrWhiteSpace(
                            cachedValue.Value))
                    {
                        throw ImportError(
                            "cmmc.workbook.formula_cached_value_required",
                            $"Worksheet '{name}' contains a formula without a cached value. Arty never executes workbook formulas.");
                    }
                }

                var reference =
                    (string?)cell.Attribute(
                        "r");

                if (
                    string.IsNullOrWhiteSpace(
                        reference))
                {
                    throw ImportError(
                        "cmmc.workbook.cell_reference_missing",
                        $"Worksheet '{name}' contains a cell without a reference.");
                }

                var column =
                    ColumnIndex(
                        reference);

                if (
                    column < 0 ||
                    column >=
                        MaximumColumns)
                {
                    throw ImportError(
                        "cmmc.workbook.column_limit",
                        $"Worksheet '{name}' contains an unsupported column reference '{reference}'.");
                }

                values[column] =
                    CellValue(
                        cell,
                        sharedStrings);
            }

            rows.Add(
                values);
        }

        return new Worksheet(
            name,
            rows);
    }

    private static string CellValue(
        XElement cell,
        IReadOnlyList<string> sharedStrings)
    {
        var type =
            (string?)cell.Attribute(
                "t");

        if (
            string.Equals(
                type,
                "inlineStr",
                StringComparison.Ordinal))
        {
            return string.Concat(
                cell.Descendants(
                        SpreadsheetNamespace +
                        "t")
                    .Select(
                        x =>
                            x.Value));
        }

        var raw =
            cell.Element(
                    SpreadsheetNamespace +
                    "v")
                ?.Value ??
            string.Empty;

        if (
            string.Equals(
                type,
                "s",
                StringComparison.Ordinal))
        {
            if (
                !int.TryParse(
                    raw,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var index) ||
                index < 0 ||
                index >=
                    sharedStrings.Count)
            {
                throw ImportError(
                    "cmmc.workbook.shared_string_invalid",
                    "The workbook contains an invalid shared-string reference.");
            }

            return sharedStrings[index];
        }

        if (
            string.Equals(
                type,
                "b",
                StringComparison.Ordinal))
        {
            return raw == "1"
                ? "TRUE"
                : "FALSE";
        }

        return raw;
    }

    private static CmmcFrameworkWorkbookMetadata
        ParseMetadata(
            Worksheet sheet)
    {
        var table =
            NamedRows(
                sheet,
                "Field",
                "Value");

        var fields =
            table.ToDictionary(
                x => Required(
                    x,
                    "Field"),
                x => Optional(
                    x,
                    "Value"),
                StringComparer.OrdinalIgnoreCase);

        return new CmmcFrameworkWorkbookMetadata(
            RequiredField(
                fields,
                "Framework Name"),
            RequiredField(
                fields,
                "Level"),
            RequiredField(
                fields,
                "Level Code"),
            RequiredField(
                fields,
                "Revision"),
            RequiredField(
                fields,
                "Revision Label"),
            Field(
                fields,
                "Description"),
            Field(
                fields,
                "Authority / Source"),
            Field(
                fields,
                "Effective Date"),
            RequiredField(
                fields,
                "Status"),
            NullableInt(
                Field(
                    fields,
                    "Expected Domains")),
            NullableInt(
                Field(
                    fields,
                    "Expected Controls")),
            NullableInt(
                Field(
                    fields,
                    "Expected Objectives")),
            YesNo(
                RequiredField(
                    fields,
                    "Supports Scoring")),
            Field(
                fields,
                "Scoring Method"),
            Field(
                fields,
                "Import Notes"));
    }

    private static IReadOnlyList<CmmcWorkbookDomain>
        ParseDomains(
            Worksheet sheet)
    {
        return NamedRows(
                sheet,
                "Framework",
                "Level Code",
                "Revision Label",
                "Domain Abbreviation",
                "Domain Name",
                "Display Order")
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "Domain Abbreviation")))
            .Select(
                x =>
                    new CmmcWorkbookDomain(
                        Required(
                            x,
                            "Framework"),
                        Required(
                            x,
                            "Level Code"),
                        Required(
                            x,
                            "Revision Label"),
                        Required(
                            x,
                            "Domain Abbreviation"),
                        Required(
                            x,
                            "Domain Name"),
                        RequiredInt(
                            x,
                            "Display Order"),
                        Optional(
                            x,
                            "Description"),
                        Optional(
                            x,
                            "Source Reference"),
                        Optional(
                            x,
                            "Tags"),
                        Optional(
                            x,
                            "Notes")))
            .ToArray();
    }

    private static IReadOnlyList<CmmcWorkbookControl>
        ParseControls(
            Worksheet sheet)
    {
        return NamedRows(
                sheet,
                "Framework",
                "Level Code",
                "Revision Label",
                "Domain Abbreviation",
                "Domain Name",
                "Control Number",
                "Full Control ID",
                "Control Title",
                "Control Statement / Requirement",
                "Points",
                "Discussion",
                "Further Discussion",
                "Display Order")
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "Full Control ID")))
            .Select(
                x =>
                    new CmmcWorkbookControl(
                        Required(
                            x,
                            "Framework"),
                        Required(
                            x,
                            "Level Code"),
                        Required(
                            x,
                            "Revision Label"),
                        Required(
                            x,
                            "Domain Abbreviation"),
                        Required(
                            x,
                            "Domain Name"),
                        Required(
                            x,
                            "Control Number"),
                        Required(
                            x,
                            "Full Control ID"),
                        Required(
                            x,
                            "Control Title"),
                        Required(
                            x,
                            "Control Statement / Requirement"),
                        Optional(
                            x,
                            "Points"),
                        Optional(
                            x,
                            "Discussion"),
                        Optional(
                            x,
                            "Further Discussion"),
                        Optional(
                            x,
                            "Source URL"),
                        RequiredInt(
                            x,
                            "Display Order"),
                        Optional(
                            x,
                            "Tags"),
                        Optional(
                            x,
                            "Notes"),
                        Optional(
                            x,
                            "Official Guide Control Page(s)"),
                        Optional(
                            x,
                            "Official Objective Page"),
                        Optional(
                            x,
                            "Official Discussion Page"),
                        Optional(
                            x,
                            "Official Further Discussion Page(s)"),
                        Optional(
                            x,
                            "Official Source Document"),
                        Optional(
                            x,
                            "Official Source URL")))
            .ToArray();
    }

    private static IReadOnlyList<CmmcWorkbookObjective>
        ParseObjectives(
            Worksheet sheet)
    {
        return NamedRows(
                sheet,
                "Framework",
                "Level Code",
                "Revision Label",
                "Domain Abbreviation",
                "Control Number",
                "Objective Suffix",
                "Parent Full Control ID",
                "Full Objective ID",
                "Objective Statement",
                "Display Order")
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "Full Objective ID")))
            .Select(
                x =>
                    new CmmcWorkbookObjective(
                        Required(
                            x,
                            "Framework"),
                        Required(
                            x,
                            "Level Code"),
                        Required(
                            x,
                            "Revision Label"),
                        Required(
                            x,
                            "Domain Abbreviation"),
                        Required(
                            x,
                            "Control Number"),
                        Required(
                            x,
                            "Objective Suffix"),
                        Required(
                            x,
                            "Parent Full Control ID"),
                        Required(
                            x,
                            "Full Objective ID"),
                        Required(
                            x,
                            "Objective Statement"),
                        Optional(
                            x,
                            "Source Reference"),
                        RequiredInt(
                            x,
                            "Display Order"),
                        Optional(
                            x,
                            "Tags"),
                        Optional(
                            x,
                            "Notes"),
                        Optional(
                            x,
                            "Official Objective Text"),
                        Optional(
                            x,
                            "Official Guide Page"),
                        Optional(
                            x,
                            "Official Source Document"),
                        Optional(
                            x,
                            "Official Source URL")))
            .ToArray();
    }

    private static IReadOnlyList<CmmcWorkbookAssociation>
        ParseAssociations(
            Worksheet sheet)
    {
        return NamedRows(
                sheet,
                "Framework",
                "Level Code",
                "Revision Label",
                "From Full Node ID",
                "Relationship Type",
                "To Full Node ID")
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "From Full Node ID")) ||
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "Relationship Type")) ||
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "To Full Node ID")) ||
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "External Target ID")))
            .Select(
                x =>
                    new CmmcWorkbookAssociation(
                        Required(
                            x,
                            "Framework"),
                        Required(
                            x,
                            "Level Code"),
                        Required(
                            x,
                            "Revision Label"),
                        Optional(
                            x,
                            "From Full Node ID"),
                        Optional(
                            x,
                            "Relationship Type"),
                        Optional(
                            x,
                            "To Full Node ID"),
                        Optional(
                            x,
                            "Target Framework"),
                        Optional(
                            x,
                            "Target Level / Revision"),
                        Optional(
                            x,
                            "External Target ID"),
                        Optional(
                            x,
                            "Rationale"),
                        Optional(
                            x,
                            "Notes")))
            .ToArray();
    }

    private static IReadOnlyList<
            CmmcWorkbookDeclaredValidation>
        ParseDeclaredValidation(
            Worksheet sheet)
    {
        return NamedRows(
                sheet,
                "Item",
                "Expected",
                "Actual",
                "Status")
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "Item")))
            .Select(
                x =>
                    new CmmcWorkbookDeclaredValidation(
                        Required(
                            x,
                            "Item"),
                        Optional(
                            x,
                            "Expected"),
                        Optional(
                            x,
                            "Actual"),
                        Optional(
                            x,
                            "Status")))
            .ToArray();
    }

    private static IReadOnlyList<
            CmmcWorkbookSourceProvenanceEntry>
        ParseSourceProvenance(
            Worksheet sheet)
    {
        return NamedRows(
                sheet,
                "Item",
                "Value",
                "Count / Status",
                "Notes")
            .Where(
                x =>
                    !string.IsNullOrWhiteSpace(
                        Optional(
                            x,
                            "Item")))
            .Select(
                x =>
                    new CmmcWorkbookSourceProvenanceEntry(
                        Required(
                            x,
                            "Item"),
                        Optional(
                            x,
                            "Value"),
                        Optional(
                            x,
                            "Count / Status"),
                        Optional(
                            x,
                            "Notes")))
            .ToArray();
    }

    private static IReadOnlyList<
            IReadOnlyDictionary<string, string>>
        NamedRows(
            Worksheet sheet,
            params string[] requiredHeaders)
    {
        var headerIndex =
            -1;

        Dictionary<int, string>? headers =
            null;

        var scanLimit =
            Math.Min(
                sheet.Rows.Count,
                25);

        for (
            var index = 0;
            index < scanLimit;
            index++)
        {
            var candidate =
                sheet.Rows[index]
                    .Where(
                        x =>
                            !string.IsNullOrWhiteSpace(
                                x.Value))
                    .ToDictionary(
                        x => x.Key,
                        x => x.Value.Trim());

            if (
                requiredHeaders.All(
                    required =>
                        candidate.Values.Any(
                            actual =>
                                string.Equals(
                                    actual,
                                    required,
                                    StringComparison.OrdinalIgnoreCase))))
            {
                headerIndex =
                    index;

                headers =
                    candidate;

                break;
            }
        }

        if (
            headerIndex < 0 ||
            headers is null)
        {
            throw ImportError(
                "cmmc.workbook.header_missing",
                $"Worksheet '{sheet.Name}' does not contain the required header set: {string.Join(", ", requiredHeaders)}.");
        }

        var duplicateHeaders =
            headers.Values
                .GroupBy(
                    x => x,
                    StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(
                    x => x.Count() > 1);

        if (duplicateHeaders is not null)
        {
            throw ImportError(
                "cmmc.workbook.duplicate_header",
                $"Worksheet '{sheet.Name}' contains duplicate header '{duplicateHeaders.Key}'.");
        }

        var result =
            new List<
                IReadOnlyDictionary<string, string>>();

        for (
            var index =
                headerIndex + 1;
            index < sheet.Rows.Count;
            index++)
        {
            var sourceRow =
                sheet.Rows[index];

            var named =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (
                var header
                in headers)
            {
                named[header.Value] =
                    sourceRow.TryGetValue(
                        header.Key,
                        out var value)
                        ? value.Trim()
                        : string.Empty;
            }

            if (
                named.Values.Any(
                    x =>
                        !string.IsNullOrWhiteSpace(
                            x)))
            {
                result.Add(
                    named);
            }
        }

        return result;
    }

    private static void EnsureRequiredSheets(
        IEnumerable<string> sheetNames)
    {
        var names =
            sheetNames.ToHashSet(
                StringComparer.Ordinal);

        var missing =
            CmmcFrameworkWorkbookConstants
                .RequiredSheets
                .Where(
                    x =>
                        !names.Contains(
                            x))
                .ToArray();

        if (missing.Length > 0)
        {
            throw ImportError(
                "cmmc.workbook.required_sheet_missing",
                $"The CMMC workbook is missing required worksheet(s): {string.Join(", ", missing)}.");
        }
    }

    private static string Required(
        IReadOnlyDictionary<string, string> row,
        string name)
    {
        var value =
            Optional(
                row,
                name);

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw ImportError(
                "cmmc.workbook.required_cell_missing",
                $"Required workbook value '{name}' is missing.");
        }

        return value;
    }

    private static string? Optional(
        IReadOnlyDictionary<string, string> row,
        string name)
    {
        return
            row.TryGetValue(
                    name,
                    out var value) &&
            !string.IsNullOrWhiteSpace(
                value)
                ? value.Trim()
                : null;
    }

    private static int RequiredInt(
        IReadOnlyDictionary<string, string> row,
        string name)
    {
        var value =
            Required(
                row,
                name);

        if (
            !int.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsed))
        {
            throw ImportError(
                "cmmc.workbook.integer_invalid",
                $"Workbook value '{name}' must be an integer.");
        }

        return parsed;
    }

    private static int? NullableInt(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        if (
            int.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsed))
        {
            return parsed;
        }

        throw ImportError(
            "cmmc.workbook.integer_invalid",
            $"Workbook value '{value}' must be an integer.");
    }

    private static bool YesNo(
        string value)
    {
        if (
            string.Equals(
                value,
                "Yes",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                value,
                "True",
                StringComparison.OrdinalIgnoreCase) ||
            value == "1")
        {
            return true;
        }

        if (
            string.Equals(
                value,
                "No",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                value,
                "False",
                StringComparison.OrdinalIgnoreCase) ||
            value == "0")
        {
            return false;
        }

        throw ImportError(
            "cmmc.workbook.boolean_invalid",
            $"Workbook boolean value '{value}' is invalid.");
    }

    private static string RequiredField(
        IReadOnlyDictionary<string, string?> fields,
        string key)
    {
        var value =
            Field(
                fields,
                key);

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw ImportError(
                "cmmc.workbook.metadata_missing",
                $"Required Framework metadata '{key}' is missing.");
        }

        return value;
    }

    private static string? Field(
        IReadOnlyDictionary<string, string?> fields,
        string key)
    {
        return
            fields.TryGetValue(
                    key,
                    out var value) &&
            !string.IsNullOrWhiteSpace(
                value)
                ? value.Trim()
                : null;
    }

    private static int ColumnIndex(
        string cellReference)
    {
        var index =
            0;

        var consumed =
            0;

        foreach (
            var character
            in cellReference)
        {
            if (
                character < 'A' ||
                character > 'Z')
            {
                break;
            }

            index =
                checked(
                    index * 26 +
                    (
                        character -
                        'A' +
                        1
                    ));

            consumed++;
        }

        return consumed == 0
            ? -1
            : index - 1;
    }

    private static XDocument ReadXml(
        ZipArchiveEntry entry)
    {
        using var stream =
            entry.Open();

        using var reader =
            XmlReader.Create(
                stream,
                new XmlReaderSettings
                {
                    DtdProcessing =
                        DtdProcessing.Prohibit,

                    XmlResolver =
                        null,

                    MaxCharactersInDocument =
                        MaximumSingleXmlBytes,

                    IgnoreComments =
                        true,

                    IgnoreProcessingInstructions =
                        true
                });

        return XDocument.Load(
            reader,
            LoadOptions.None);
    }

    private static ZipArchiveEntry
        GetRequiredEntry(
            ZipArchive archive,
            string name)
    {
        return GetEntry(
                archive,
                name)
            ?? throw ImportError(
                "cmmc.workbook.package_entry_missing",
                $"Required OOXML package entry '{name}' is missing.");
    }

    private static ZipArchiveEntry? GetEntry(
        ZipArchive archive,
        string name)
    {
        return archive.Entries
            .SingleOrDefault(
                x =>
                    string.Equals(
                        x.FullName
                            .Replace(
                                '\\',
                                '/'),
                        name,
                        StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeZipPath(
        string baseDirectory,
        string target)
    {
        var parts =
            new List<string>();

        foreach (
            var part
            in (
                baseDirectory +
                "/" +
                target
                    .TrimStart(
                        '/')
            )
            .Replace(
                '\\',
                '/')
            .Split(
                '/',
                StringSplitOptions
                    .RemoveEmptyEntries))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                if (parts.Count == 0)
                {
                    throw ImportError(
                        "cmmc.workbook.invalid_relationship_path",
                        "The OOXML workbook contains an invalid relationship path.");
                }

                parts.RemoveAt(
                    parts.Count - 1);

                continue;
            }

            parts.Add(
                part);
        }

        return string.Join(
            "/",
            parts);
    }

    private static string RequiredAttribute(
        XElement element,
        string name)
    {
        return
            (string?)element.Attribute(
                name)
            ?? throw ImportError(
                "cmmc.workbook.attribute_missing",
                $"Required OOXML attribute '{name}' is missing.");
    }

    private static CmmcWorkbookImportException
        ImportError(
            string code,
            string message)
    {
        return new CmmcWorkbookImportException(
            code,
            message);
    }

    private sealed record Worksheet(
        string Name,
        IReadOnlyList<
            IReadOnlyDictionary<int, string>>
            Rows);
}
