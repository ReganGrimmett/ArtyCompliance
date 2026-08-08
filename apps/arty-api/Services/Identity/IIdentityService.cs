using Arty.Contracts.Identity;

namespace Arty.Api.Services.Identity;

public interface IIdentityService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);

    Task<AuthResponse?> LoginAsync(LoginRequest request);
}