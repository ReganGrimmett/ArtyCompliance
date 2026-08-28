using System.Net.Mail;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Assessments;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

internal sealed class
    AssessmentPointOfContactTenantService
{
    private const int MaximumDirectoryResults =
        50;

    public async Task<
        AssessmentPointOfContactTenantSnapshot?>
        GetAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var assessment =
            await db.Assessments
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                        assessmentId)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.IsFinalized,
                            x.VersionNumber,
                            x.ConcurrencyToken
                        })
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        var assignments =
            await db
                .Set<
                    AssessmentPointOfContactAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsActive)
                .OrderByDescending(
                    x => x.IsPrimary)
                .ThenBy(
                    x =>
                        x.DisplayNameSnapshot)
                .ThenBy(
                    x =>
                        x.AssignedAtUtc)
                .Select(
                    x =>
                        new AssessmentPointOfContactTenantAssignment(
                            x.Id,
                            x.ArtyUserId,
                            x.OrganizationContactId,
                            x.DisplayNameSnapshot,
                            x.EmailSnapshot,
                            x.PhoneSnapshot,
                            x.TitleSnapshot,
                            x.IsPrimary,
                            x.AssignedAtUtc,
                            x.ConcurrencyToken))
                .ToArrayAsync(
                    cancellationToken);

        var storedIds =
            assignments
                .Where(
                    x =>
                        x.OrganizationContactId
                            .HasValue)
                .Select(
                    x =>
                        x.OrganizationContactId!
                            .Value)
                .Distinct()
                .ToArray();

        if (storedIds.Length > 0)
        {
            var ownedCount =
                await db
                    .Set<OrganizationContact>()
                    .AsNoTracking()
                    .CountAsync(
                        contact =>
                            storedIds.Contains(
                                contact.Id) &&
                            contact.OrganizationId ==
                                organizationId,
                        cancellationToken);

            if (
                ownedCount !=
                    storedIds.Length)
            {
                throw Conflict(
                    "One or more Assessment contacts do not belong to the Target Organization.");
            }
        }

        return new AssessmentPointOfContactTenantSnapshot(
            assessment.Id,
            assessment.IsFinalized,
            assignments,
            assessment.VersionNumber,
            assessment.ConcurrencyToken);
    }

    public async Task<bool>
        AssessmentExistsAsync(
            TenantDbContext db,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default) =>
        await db.Assessments
            .AsNoTracking()
            .AnyAsync(
                x =>
                    x.Id ==
                    assessmentId,
                cancellationToken);

    public async Task<
        IReadOnlyList<OrganizationContactResult>>
        ListStoredContactsAsync(
            TenantDbContext db,
            Guid organizationId,
            string? search,
            CancellationToken cancellationToken =
                default)
    {
        var normalizedSearch =
            NormalizeSearch(
                search);

        var query =
            db
                .Set<OrganizationContact>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.OrganizationId ==
                            organizationId &&
                        x.IsActive);

        if (
            !string.IsNullOrWhiteSpace(
                normalizedSearch))
        {
            query =
                query.Where(
                    contact =>
                        contact.DisplayName
                            .ToLower()
                            .Contains(
                                normalizedSearch) ||
                        (
                            contact.Email != null &&
                            contact.Email
                                .ToLower()
                                .Contains(
                                    normalizedSearch)
                        ) ||
                        (
                            contact.Title != null &&
                            contact.Title
                                .ToLower()
                                .Contains(
                                    normalizedSearch)
                        ));
        }

        return await query
            .OrderBy(
                x => x.DisplayName)
            .ThenBy(
                x => x.Email)
            .Take(
                MaximumDirectoryResults)
            .Select(
                x =>
                    new OrganizationContactResult(
                        x.Id,
                        x.OrganizationId,
                        x.DisplayName,
                        x.Email,
                        x.Phone,
                        x.Title,
                        x.IsActive,
                        x.ConcurrencyToken))
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<OrganizationContactResult>
        CreateStoredContactAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateOrganizationContactRequest request,
            ActiveSecurityContext current,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var displayName =
            RequireText(
                request.DisplayName,
                "Contact name",
                200);

        var email =
            OptionalText(
                request.Email,
                "Email",
                320);

        var phone =
            OptionalText(
                request.Phone,
                "Phone",
                100);

        var title =
            OptionalText(
                request.Title,
                "Title",
                200);

        if (
            email is not null &&
            (
                !MailAddress.TryCreate(
                    email,
                    out var parsed) ||
                !string.Equals(
                    parsed.Address,
                    email,
                    StringComparison.OrdinalIgnoreCase)
            )
        )
        {
            throw Validation(
                "Contact email address is invalid.");
        }

        var now =
            DateTime.UtcNow;

        var contact =
            new OrganizationContact
            {
                OrganizationId =
                    organizationId,

                DisplayName =
                    displayName,

                Email =
                    email,

                Phone =
                    phone,

                Title =
                    title,

                IsActive =
                    true,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<OrganizationContact>()
            .Add(
                contact);

        await SaveAsync(
            db,
            cancellationToken);

        return new OrganizationContactResult(
            contact.Id,
            contact.OrganizationId,
            contact.DisplayName,
            contact.Email,
            contact.Phone,
            contact.Title,
            contact.IsActive,
            contact.ConcurrencyToken);
    }

    public async Task ReplaceAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid assessmentId,
        ReplaceAssessmentPointsOfContactRequest
            request,
        IReadOnlyDictionary<
            Guid,
            AssessmentPointOfContactUserOption>
            resolvedUsers,
        ActiveSecurityContext current,
        CancellationToken cancellationToken =
            default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ArgumentNullException.ThrowIfNull(
            resolvedUsers);

        var requested =
            request.PointsOfContact ??
            Array.Empty<
                AssessmentPointOfContactSelection>();

        ValidateSelections(
            requested);

        var requestedContactIds =
            requested
                .Where(
                    x =>
                        x.OrganizationContactId
                            .HasValue)
                .Select(
                    x =>
                        x.OrganizationContactId!
                            .Value)
                .Distinct()
                .ToArray();

        var storedContacts =
            requestedContactIds.Length ==
                0
                ? Array.Empty<
                    OrganizationContact>()
                : await db
                    .Set<OrganizationContact>()
                    .AsNoTracking()
                    .Where(
                        contact =>
                            requestedContactIds
                                .Contains(
                                    contact.Id) &&
                            contact.OrganizationId ==
                                organizationId &&
                            contact.IsActive)
                    .ToArrayAsync(
                        cancellationToken);

        if (
            storedContacts.Length !=
                requestedContactIds.Length)
        {
            throw Validation(
                "One or more stored contacts are unavailable or do not belong to the Target Organization.");
        }

        var contactsById =
            storedContacts.ToDictionary(
                x => x.Id);

        var resolved =
            new List<
                AssessmentPointOfContactResolvedSelection>(
                    requested.Count);

        foreach (var selection in requested)
        {
            if (
                selection.ArtyUserId
                    .HasValue)
            {
                if (
                    !resolvedUsers.TryGetValue(
                        selection
                            .ArtyUserId
                            .Value,
                        out var user))
                {
                    throw Validation(
                        "One or more selected Arty users are not active members of the Target Organization.");
                }

                resolved.Add(
                    new AssessmentPointOfContactResolvedSelection(
                        user.UserId,
                        null,
                        user.DisplayName,
                        user.Email,
                        null,
                        null,
                        selection.IsPrimary));

                continue;
            }

            var contact =
                contactsById[
                    selection
                        .OrganizationContactId!
                        .Value];

            resolved.Add(
                new AssessmentPointOfContactResolvedSelection(
                    null,
                    contact.Id,
                    contact.DisplayName,
                    contact.Email,
                    contact.Phone,
                    contact.Title,
                    selection.IsPrimary));
        }

        var assessment =
            await db.Assessments
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments cannot change Organization Points of Contact.");
        }

        if (
            assessment.ConcurrencyToken !=
                request.ExpectedConcurrencyToken)
        {
            throw Conflict(
                "The Assessment changed concurrently. Reload it before updating Points of Contact.");
        }

        var now =
            DateTime.UtcNow;

        var existing =
            await db
                .Set<
                    AssessmentPointOfContactAssignment>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsActive)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var assignment in existing)
        {
            assignment.IsActive =
                false;

            assignment.IsPrimary =
                false;

            assignment.RemovedByUserId =
                current.UserId;

            assignment.RemovedAtUtc =
                now;

            assignment.ConcurrencyToken =
                Guid.NewGuid();
        }

        foreach (var selection in resolved)
        {
            db.Set<
                    AssessmentPointOfContactAssignment>()
                .Add(
                    new AssessmentPointOfContactAssignment
                    {
                        AssessmentId =
                            assessmentId,

                        ArtyUserId =
                            selection.ArtyUserId,

                        OrganizationContactId =
                            selection
                                .OrganizationContactId,

                        DisplayNameSnapshot =
                            selection.DisplayName,

                        EmailSnapshot =
                            selection.Email,

                        PhoneSnapshot =
                            selection.Phone,

                        TitleSnapshot =
                            selection.Title,

                        IsPrimary =
                            selection.IsPrimary,

                        IsActive =
                            true,

                        AssignedByUserId =
                            current.UserId,

                        AssignedAtUtc =
                            now,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    });
        }

        assessment.VersionNumber =
            checked(
                assessment.VersionNumber +
                1);

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        assessment.UpdatedByUserId =
            current.UserId;

        assessment.UpdatedAtUtc =
            now;

        db.AssessmentRevisions.Add(
            new AssessmentRevision
            {
                AssessmentId =
                    assessment.Id,

                VersionNumber =
                    assessment.VersionNumber,

                EventType =
                    AssessmentRevisionEventTypes
                        .PointsOfContactUpdated,

                SnapshotJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            assessment.Id,
                            assessment.Name,
                            assessment.VersionNumber,
                            assessment.ConcurrencyToken,

                            PointsOfContact =
                                resolved
                                    .Select(
                                        contact =>
                                            new
                                            {
                                                contact.ArtyUserId,
                                                contact.OrganizationContactId,
                                                contact.DisplayName,
                                                contact.Email,
                                                contact.Phone,
                                                contact.Title,
                                                contact.IsPrimary
                                            })
                                    .ToArray()
                        }),

                Reason =
                    "Assessment Organization Points of Contact updated.",

                ChangedByUserId =
                    current.UserId,

                TargetOrganizationId =
                    current.TargetOrganizationId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                OccurredAtUtc =
                    now
            });

        await SaveAsync(
            db,
            cancellationToken);
    }

    private static void ValidateSelections(
        IReadOnlyList<
            AssessmentPointOfContactSelection>
            selections)
    {
        if (
            selections.Count(
                x => x.IsPrimary) >
            1)
        {
            throw Validation(
                "Only one Organization Point of Contact can be Primary.");
        }

        foreach (var selection in selections)
        {
            var sourceCount =
                (
                    selection.ArtyUserId
                        .HasValue
                    ? 1
                    : 0
                ) +
                (
                    selection
                        .OrganizationContactId
                        .HasValue
                    ? 1
                    : 0
                );

            if (sourceCount != 1)
            {
                throw Validation(
                    "Each Point of Contact must reference exactly one Arty user or one stored Organization contact.");
            }

            if (
                selection.ArtyUserId ==
                    Guid.Empty ||
                selection
                    .OrganizationContactId ==
                    Guid.Empty)
            {
                throw Validation(
                    "Point of Contact identifiers cannot be empty.");
            }
        }

        var duplicateArtyUsers =
            selections
                .Where(
                    x =>
                        x.ArtyUserId
                            .HasValue)
                .GroupBy(
                    x =>
                        x.ArtyUserId!
                            .Value)
                .Any(
                    group =>
                        group.Count() >
                            1);

        if (duplicateArtyUsers)
        {
            throw Validation(
                "The same Arty user cannot be assigned as a Point of Contact more than once.");
        }

        var duplicateStoredContacts =
            selections
                .Where(
                    x =>
                        x.OrganizationContactId
                            .HasValue)
                .GroupBy(
                    x =>
                        x.OrganizationContactId!
                            .Value)
                .Any(
                    group =>
                        group.Count() >
                            1);

        if (duplicateStoredContacts)
        {
            throw Validation(
                "The same stored Organization contact cannot be assigned more than once.");
        }
    }

    private static string RequireText(
        string? value,
        string label,
        int maximumLength)
    {
        var normalized =
            value?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(
                normalized))
        {
            throw Validation(
                $"{label} is required.");
        }

        if (
            normalized.Length >
                maximumLength)
        {
            throw Validation(
                $"{label} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? OptionalText(
        string? value,
        string label,
        int maximumLength)
    {
        var normalized =
            value?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(
                normalized))
        {
            return null;
        }

        if (
            normalized.Length >
                maximumLength)
        {
            throw Validation(
                $"{label} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string NormalizeSearch(
        string? search)
    {
        var normalized =
            search?
                .Trim()
                .ToLowerInvariant() ??
            string.Empty;

        if (normalized.Length > 200)
        {
            throw Validation(
                "Contact search cannot exceed 200 characters.");
        }

        return normalized;
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw new AssessmentPointOfContactTenantException(
                StatusCodes.Status409Conflict,
                "assessment.poc.concurrent",
                "The Assessment or contact data changed concurrently.",
                exception);
        }
        catch (
            DbUpdateException
                exception)
        {
            throw new AssessmentPointOfContactTenantException(
                StatusCodes.Status409Conflict,
                "assessment.poc.persistence_conflict",
                "The Point of Contact update violated a persistence constraint.",
                exception);
        }
    }

    private static
        AssessmentPointOfContactTenantException
        Validation(
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            "assessment.poc.validation",
            message);

    private static
        AssessmentPointOfContactTenantException
        NotFound(
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            "assessment.poc.not_found",
            message);

    private static
        AssessmentPointOfContactTenantException
        Conflict(
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            "assessment.poc.conflict",
            message);
}

internal sealed class
    AssessmentPointOfContactTenantException
    : Exception
{
    public AssessmentPointOfContactTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException =
            null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}