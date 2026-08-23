using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.UserPreferences;

public sealed class UserPreferenceService
{
    private readonly ArtyDbContext _db;

    public UserPreferenceService(
        ArtyDbContext db)
    {
        _db = db;
    }

    public async Task<UserPreference> GetAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var existing =
            await _db.Set<UserPreference>()
                .SingleOrDefaultAsync(
                    x => x.UserId == userId,
                    cancellationToken);

        if (existing != null)
        {
            return existing;
        }

        var preference =
            new UserPreference
            {
                UserId = userId
            };

        _db.Set<UserPreference>()
            .Add(preference);

        await _db.SaveChangesAsync(
            cancellationToken);

        return preference;
    }

    public async Task<UserPreference> UpdateAsync(
        Guid userId,
        UserPreferenceUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var preference =
            await GetAsync(
                userId,
                cancellationToken);

        preference.Theme =
            request.Theme;

        preference.DashboardLayout =
            request.DashboardLayout;

        preference.TablePreferencesJson =
            request.TablePreferencesJson;

        preference.SavedViewsJson =
            request.SavedViewsJson;

        preference.UpdatedAtUtc =
            DateTime.UtcNow;

        await _db.SaveChangesAsync(
            cancellationToken);

        return preference;
    }
}

public sealed record UserPreferenceUpdateRequest(
    string Theme,
    string DashboardLayout,
    string TablePreferencesJson,
    string SavedViewsJson);
