using System;
using System.Collections.Generic;
using System.Linq;

namespace Arty.Application.ComplianceOperations;

/// <summary>
/// Canonical primary classification keys for Compliance Operations
/// users. Persisted values must remain stable.
/// </summary>
public static class ComplianceUserClassificationKeys
{
    public const string Cui = "CUI";
    public const string Spa = "SPA";
    public const string Crma = "CRMA";
    public const string OutOfScope = "OOS";
    public const string Unclassified = "Unclassified";

    public static IReadOnlyList<string> All { get; } =
        Array.AsReadOnly(
            new[]
            {
                Cui,
                Spa,
                Crma,
                OutOfScope,
                Unclassified
            });

    public static bool IsSupported(
        string? value) =>
        value is not null &&
        All.Contains(
            value,
            StringComparer.Ordinal);

    public static bool IsOutOfScope(
        string? value) =>
        string.Equals(
            value,
            OutOfScope,
            StringComparison.Ordinal);
}

/// <summary>
/// Canonical primary classification keys for Compliance Operations
/// devices. Persisted values must remain stable.
/// </summary>
public static class ComplianceDeviceClassificationKeys
{
    public const string Cui = "CUI";
    public const string Spa = "SPA";
    public const string Crma = "CRMA";
    public const string Sa = "SA";
    public const string Ot = "OT";
    public const string Gfe = "GFE";
    public const string OutOfScope = "OOS";
    public const string Unclassified = "Unclassified";

    public static IReadOnlyList<string> All { get; } =
        Array.AsReadOnly(
            new[]
            {
                Cui,
                Spa,
                Crma,
                Sa,
                Ot,
                Gfe,
                OutOfScope,
                Unclassified
            });

    public static bool IsSupported(
        string? value) =>
        value is not null &&
        All.Contains(
            value,
            StringComparer.Ordinal);

    public static bool IsOutOfScope(
        string? value) =>
        string.Equals(
            value,
            OutOfScope,
            StringComparison.Ordinal);
}