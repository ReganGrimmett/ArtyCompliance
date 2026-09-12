using System.Security.Cryptography;
using System.Text.Json;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

const string OfficialSourceUrl =
    "https://dodcio.defense.gov/Portals/0/Documents/CMMC/AssessmentGuideL2v2.pdf";

var arguments =
    ParseArguments(args);

var workbookPath =
    Required(
        arguments,
        "--workbook");

var guidePath =
    Required(
        arguments,
        "--guide");

var manifestPath =
    Required(
        arguments,
        "--output-manifest");

var reportPath =
    Required(
        arguments,
        "--output-report");

if (!File.Exists(workbookPath))
{
    throw new FileNotFoundException(
        "CMMC workbook was not found.",
        workbookPath);
}

if (!File.Exists(guidePath))
{
    throw new FileNotFoundException(
        "CMMC Assessment Guide was not found.",
        guidePath);
}

var workbook =
    CmmcFrameworkWorkbookParser.Parse(
        workbookPath);

var structural =
    CmmcFrameworkWorkbookValidator.Validate(
        workbook);

if (!structural.IsStructurallyValid)
{
    var structuralErrors =
        string.Join(
            Environment.NewLine,
            structural.Errors.Select(
                x =>
                    $"{x.Code}: {x.Message}"));

    throw new InvalidOperationException(
        "The incoming workbook failed structural validation before authoritative source alignment." +
        Environment.NewLine +
        structuralErrors);
}

var guideHash =
    ComputeSha256(
        guidePath);

var pages =
    new List<CmmcAssessmentGuidePage>();

using (
    var document =
        PdfDocument.Open(
            guidePath))
{
    foreach (
        var page
        in document.GetPages())
    {
        pages.Add(
            new CmmcAssessmentGuidePage(
                page.Number,
                ContentOrderTextExtractor
                    .GetText(
                        page)));
    }
}

var manifest =
    CmmcAssessmentGuideSourceExtractor
        .Extract(
            pages,
            workbook,
            guideHash,
            OfficialSourceUrl);

var alignment =
    CmmcAuthoritativeSourceAlignmentValidator
        .Validate(
            workbook,
            manifest);

var finalValidation =
    CmmcFrameworkWorkbookValidator
        .Validate(
            workbook,
            sourceAlignmentValidated:
                alignment.IsAligned);

var baseline =
    BuiltInCmmcFrameworkCatalog
        .Current
        .Frameworks
        .Single(
            x =>
                x.Code ==
                CmmcFrameworkWorkbookConstants
                    .FrameworkCode);

var reconciliation =
    CmmcFrameworkReconciliationPlanner
        .Create(
            workbook,
            finalValidation,
            baseline);

var serializerOptions =
    new JsonSerializerOptions
    {
        PropertyNamingPolicy =
            JsonNamingPolicy.CamelCase,

        WriteIndented =
            true
    };

EnsureParentDirectory(
    manifestPath);

EnsureParentDirectory(
    reportPath);

await File.WriteAllTextAsync(
    manifestPath,
    JsonSerializer.Serialize(
        manifest,
        serializerOptions));

var report =
    string.Join(
        Environment.NewLine,
        new[]
        {
            "STEP 238C - CMMC AUTHORITATIVE SOURCE RECONCILIATION",
            string.Empty,
            $"Workbook: {Path.GetFullPath(workbookPath)}",
            $"Workbook SHA256: {workbook.SourceSha256}",
            $"Assessment Guide: {Path.GetFullPath(guidePath)}",
            $"Assessment Guide SHA256: {guideHash}",
            $"PDF pages extracted: {pages.Count}",
            $"PDF-to-guide page offset: {manifest.PdfToGuidePageOffset}",
            $"Controls extracted: {manifest.Controls.Count}",
            $"Objectives extracted: {manifest.ObjectiveCount}",
            string.Empty,
            CmmcAuthoritativeSourceAlignmentValidator
                .BuildReport(
                    alignment),
            string.Empty,
            CmmcFrameworkReconciliationPlanner
                .BuildReport(
                    reconciliation),
            string.Empty,
            "IMPORTANT",
            "No Framework record, Framework Version, Assessment, Artifact mapping, Evidence record, Document relationship, or activation pointer was modified.",
            "The authoritative manifest and report are development reconciliation outputs only."
        });

await File.WriteAllTextAsync(
    reportPath,
    report);

Console.WriteLine(
    $"STEP238C_WORKBOOK_SHA256={workbook.SourceSha256}");

Console.WriteLine(
    $"STEP238C_GUIDE_SHA256={guideHash}");

Console.WriteLine(
    $"STEP238C_GUIDE_CONTROLS={manifest.Controls.Count}");

Console.WriteLine(
    $"STEP238C_GUIDE_OBJECTIVES={manifest.ObjectiveCount}");

Console.WriteLine(
    $"STEP238C_ALIGNMENT_ERRORS={alignment.Errors.Count}");

Console.WriteLine(
    $"STEP238C_ALIGNMENT_WARNINGS={alignment.Warnings.Count}");

Console.WriteLine(
    $"STEP238C_ALIGNMENT_STATUS={(alignment.IsAligned ? "PASS" : "REQUIRES_REVIEW")}");

Console.WriteLine(
    $"STEP238C_MANIFEST={Path.GetFullPath(manifestPath)}");

Console.WriteLine(
    $"STEP238C_REPORT={Path.GetFullPath(reportPath)}");

Console.WriteLine(
    "STEP238C_NO_DATABASE_MUTATION");

Console.WriteLine(
    "STEP238C_NO_FRAMEWORK_ACTIVATION");

static Dictionary<string, string> ParseArguments(
    string[] values)
{
    if (values.Length % 2 != 0)
    {
        throw new ArgumentException(
            "Arguments must be supplied as --name value pairs.");
    }

    var result =
        new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

    for (
        var index = 0;
        index < values.Length;
        index += 2)
    {
        if (
            !values[index].StartsWith(
                "--",
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Invalid argument name '{values[index]}'.");
        }

        if (
            !result.TryAdd(
                values[index],
                values[index + 1]))
        {
            throw new ArgumentException(
                $"Duplicate argument '{values[index]}'.");
        }
    }

    return result;
}

static string Required(
    IReadOnlyDictionary<string, string> values,
    string key)
{
    if (
        !values.TryGetValue(
            key,
            out var value) ||
        string.IsNullOrWhiteSpace(
            value))
    {
        throw new ArgumentException(
            $"Required argument '{key}' is missing.");
    }

    return value;
}

static string ComputeSha256(
    string path)
{
    using var stream =
        File.OpenRead(
            path);

    return Convert
        .ToHexString(
            SHA256.HashData(
                stream))
        .ToLowerInvariant();
}

static void EnsureParentDirectory(
    string path)
{
    var directory =
        Path.GetDirectoryName(
            Path.GetFullPath(
                path));

    if (
        !string.IsNullOrWhiteSpace(
            directory))
    {
        Directory.CreateDirectory(
            directory);
    }
}
