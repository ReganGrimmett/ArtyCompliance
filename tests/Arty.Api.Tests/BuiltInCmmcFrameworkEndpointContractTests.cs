namespace Arty.Api.Tests.Frameworks;

public sealed class BuiltInCmmcFrameworkEndpointContractTests
{
    [Fact]
    public void AuthoritativeFrameworks_AreProtectedFromMutation()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Endpoints/FrameworksEndpoints.cs");

        foreach (
            var methodName
            in new[]
            {
                "UpdateFrameworkAsync",
                "ArchiveFrameworkAsync",
                "CreateFrameworkVersionAsync",
                "ReplaceFrameworkVersionAsync",
                "PublishFrameworkVersionAsync",
                "ArchiveFrameworkVersionAsync"
            })
        {
            var method =
                ExtractMethod(
                    source,
                    methodName);

            Assert.Contains(
                "AuthoritativeFrameworkConflict",
                method,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "FrameworkLayers.Authoritative",
            source,
            StringComparison.Ordinal);
    }

    private static string ExtractMethod(
        string source,
        string methodName)
    {
        var start =
            source.IndexOf(
                methodName + "(",
                StringComparison.Ordinal);

        Assert.True(
            start >= 0,
            $"Method '{methodName}' was not found.");

        var next =
            source.IndexOf(
                "    private static ",
                start +
                    methodName.Length,
                StringComparison.Ordinal);

        if (next < 0)
        {
            next =
                source.Length;
        }

        return source.Substring(
            start,
            next - start);
    }

    private static string ReadRepositoryFile(
        string relativePath)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    current.FullName,
                    relativePath.Replace(
                        '/',
                        Path.DirectorySeparatorChar));

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            $"Repository file '{relativePath}' was not found.");
    }
}