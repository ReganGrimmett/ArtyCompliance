using System.IO.Compression;
using System.Text;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcFrameworkWorkbookParserTests
{
    [Fact]
    public void NonOoxmlPayload_IsRejected()
    {
        using var stream =
            new MemoryStream(
                Encoding.UTF8.GetBytes(
                    "not-an-xlsx"));

        var exception =
            Assert.Throws<
                CmmcWorkbookImportException>(
                    () =>
                        CmmcFrameworkWorkbookParser
                            .Parse(
                                stream));

        Assert.Equal(
            "cmmc.workbook.invalid_ooxml",
            exception.Code);
    }

    [Fact]
    public void FormulaInRequiredWorksheet_IsRejected()
    {
        using var stream =
            BuildWorkbook(
                formulaSheet:
                    "Controls");

        var exception =
            Assert.Throws<
                CmmcWorkbookImportException>(
                    () =>
                        CmmcFrameworkWorkbookParser
                            .Parse(
                                stream));

        Assert.Equal(
            "cmmc.workbook.formula_denied",
            exception.Code);
    }

    [Fact]
    public void CachedFormulaInImportValidation_IsPermittedByFormulaPolicy()
    {
        using var stream =
            BuildWorkbook(
                formulaSheet:
                    "Import_Validation");

        var exception =
            Record.Exception(
                () =>
                    CmmcFrameworkWorkbookParser
                        .Parse(
                            stream));

        if (exception is not null)
        {
            var importException =
                Assert.IsType<
                    CmmcWorkbookImportException>(
                        exception);

            Assert.NotEqual(
                "cmmc.workbook.formula_denied",
                importException.Code);

            Assert.NotEqual(
                "cmmc.workbook.formula_cached_value_required",
                importException.Code);
        }
    }

    [Fact]
    public void FormulaInImportValidationWithoutCachedValue_IsRejected()
    {
        using var stream =
            BuildWorkbook(
                formulaSheet:
                    "Import_Validation",
                includeFormulaCachedValue:
                    false);

        var exception =
            Assert.Throws<
                CmmcWorkbookImportException>(
                    () =>
                        CmmcFrameworkWorkbookParser
                            .Parse(
                                stream));

        Assert.Equal(
            "cmmc.workbook.formula_cached_value_required",
            exception.Code);
    }
    [Fact]
    public void ExternalWorkbookRelationship_IsRejected()
    {
        using var stream =
            BuildWorkbook(
                externalRelationship:
                    true);

        var exception =
            Assert.Throws<
                CmmcWorkbookImportException>(
                    () =>
                        CmmcFrameworkWorkbookParser
                            .Parse(
                                stream));

        Assert.Equal(
            "cmmc.workbook.external_relationship_denied",
            exception.Code);
    }

    private static MemoryStream BuildWorkbook(
        string? formulaSheet = null,
        bool externalRelationship = false,
        bool includeFormulaCachedValue = true)
    {
        var output =
            new MemoryStream();

        using (
            var archive =
                new ZipArchive(
                    output,
                    ZipArchiveMode.Create,
                    leaveOpen:
                        true))
        {
            var sheetNames =
                CmmcFrameworkWorkbookConstants
                    .RequiredSheets
                    .ToArray();

            var workbookSheets =
                new StringBuilder();

            var relationships =
                new StringBuilder();

            for (
                var index = 0;
                index < sheetNames.Length;
                index++)
            {
                var relationshipId =
                    $"rId{index + 1}";

                workbookSheets.Append(
                    $"<sheet name=\"{sheetNames[index]}\" sheetId=\"{index + 1}\" r:id=\"{relationshipId}\"/>");

                var mode =
                    externalRelationship &&
                    index == 0
                        ? " TargetMode=\"External\""
                        : string.Empty;

                var target =
                    externalRelationship &&
                    index == 0
                        ? "https://example.invalid/external.xml"
                        : $"worksheets/sheet{index + 1}.xml";

                relationships.Append(
                    $"<Relationship Id=\"{relationshipId}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"{target}\"{mode}/>");
            }

            WriteEntry(
                archive,
                "xl/workbook.xml",
                $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                          xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets>{workbookSheets}</sheets>
                </workbook>
                """);

            WriteEntry(
                archive,
                "xl/_rels/workbook.xml.rels",
                $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  {relationships}
                </Relationships>
                """);

            for (
                var index = 0;
                index < sheetNames.Length;
                index++)
            {
                var sheetName =
                    sheetNames[index];

                var cachedFormulaValue =
                    includeFormulaCachedValue
                        ? "<v>2</v>"
                        : string.Empty;

                var body =
                    string.Equals(
                        formulaSheet,
                        sheetName,
                        StringComparison.Ordinal)
                        ? $"""
                          <row r="1">
                            <c r="A1">
                              <f>1+1</f>
                              {cachedFormulaValue}
                            </c>
                          </row>
                          """
                        : string.Empty;

                WriteEntry(
                    archive,
                    $"xl/worksheets/sheet{index + 1}.xml",
                    $"""
                    <?xml version="1.0" encoding="UTF-8"?>
                    <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                      <sheetData>{body}</sheetData>
                    </worksheet>
                    """);
            }
        }

        output.Position =
            0;

        return output;
    }

    private static void WriteEntry(
        ZipArchive archive,
        string name,
        string content)
    {
        var entry =
            archive.CreateEntry(
                name,
                CompressionLevel.Fastest);

        using var stream =
            entry.Open();

        using var writer =
            new StreamWriter(
                stream,
                new UTF8Encoding(
                    encoderShouldEmitUTF8Identifier:
                        false));

        writer.Write(
            content);
    }
}
