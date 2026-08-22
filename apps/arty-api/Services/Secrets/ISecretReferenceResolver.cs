namespace Arty.Api.Services.Secrets;

public interface ISecretReferenceResolver
{
    Task<string> ResolveAsync(
        string secretReference,
        CancellationToken cancellationToken = default);
}

public sealed class SecretReferenceResolutionException
    : Exception
{
    public SecretReferenceResolutionException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}