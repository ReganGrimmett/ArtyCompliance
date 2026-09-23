using System.Text.Json;
using Arty.Api.Services.ComplianceOperations.Microsoft;

namespace Arty.Api.Services.Administration;

/// <summary>
/// Reads one explicitly chosen Enterprise Application. It does not scan all
/// directory users, expand nested groups, or interpret application role names
/// as Arty roles. A missing/inaccessible page fails the entire preview.
/// </summary>
public sealed class ApplicationUserAssignmentReader(
    IApplicationUserAssignmentPages pages,
    ApplicationUserSyncPreviewLimits? limits = null)
{
    private readonly ApplicationUserSyncPreviewLimits _limits = limits ?? new();

    public async Task<ApplicationUserAssignmentSnapshot> ReadAsync(
        ComplianceMicrosoftResolvedConnection connection,
        ComplianceMicrosoftExecutionContext execution,
        Guid applicationId,
        Func<CancellationToken, Task> verifyAuthority,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(execution);
        ArgumentNullException.ThrowIfNull(verifyAuthority);
        var interactiveExecution =
            execution.RequestedByUserId.HasValue &&
            execution.RequestedByUserId.Value != Guid.Empty;

        var scheduledSystemExecution =
            !execution.RequestedByUserId.HasValue &&
            !execution.ActorOrganizationId.HasValue &&
            string.Equals(
                execution.AccessPath,
                "System",
                StringComparison.Ordinal) &&
            string.Equals(
                execution.Designation,
                "ScheduledEnterpriseApplicationSync",
                StringComparison.Ordinal) &&
            !execution.AccessGrantId.HasValue;

        if (applicationId == Guid.Empty || connection.TargetOrganizationId == Guid.Empty ||
            execution.TargetOrganizationId != connection.TargetOrganizationId ||
            (!interactiveExecution && !scheduledSystemExecution))
            throw Error(400, "request_invalid", "A valid application and target execution context are required.");
        if (_limits.MaximumPages < 1 || _limits.MaximumUsers < 1 ||
            _limits.MaximumAssignments < 1 || _limits.MaximumOrigins < 1)
            throw new InvalidOperationException("Application user preview limits must be positive.");

        var started = DateTime.UtcNow;
        var pageCount = 0;
        var applicationRows = await ReadCollection(
            "/v1.0/servicePrincipals",
            "$filter=" + Uri.EscapeDataString($"appId eq '{applicationId:D}'") +
            "&$select=id,appId,displayName,accountEnabled,appRoleAssignmentRequired,appRoles",
            ["Application.Read.All"], 2);
        if (applicationRows.Count != 1)
            throw Error(409, "application_not_unique",
                "The selected Enterprise Application must resolve to exactly one service principal.");

        var application = applicationRows[0];
        if (GuidValue(application, "appId") != applicationId)
            throw InvalidSource("Application identity did not match the request.");
        var servicePrincipalId = GuidValue(application, "id");
        var applicationName = Text(application, "displayName", 256)!;
        var applicationEnabled = Boolean(application, "accountEnabled");
        var assignmentRequired = Boolean(application, "appRoleAssignmentRequired");
        var rolesElement = Property(application, "appRoles");
        if (rolesElement.ValueKind != JsonValueKind.Array)
            throw InvalidSource("The application role catalog is missing.");

        var roles = new Dictionary<Guid, Role>();
        foreach (var roleElement in rolesElement.EnumerateArray())
        {
            var roleId = GuidValue(roleElement, "id");
            var allowedTypes = Property(roleElement, "allowedMemberTypes");
            if (allowedTypes.ValueKind != JsonValueKind.Array ||
                allowedTypes.EnumerateArray().Any(value => value.ValueKind != JsonValueKind.String))
                throw InvalidSource("The application role member types are invalid.");
            var role = new Role(
                Text(roleElement, "displayName", 256)!,
                Text(roleElement, "value", 256, optional: true),
                Boolean(roleElement, "isEnabled"),
                allowedTypes.EnumerateArray().Any(value => value.GetString() == "User"));
            if (!roles.TryAdd(roleId, role))
                throw InvalidSource("The application role catalog contains duplicate identities.");
        }

        var assignments = await ReadCollection(
            $"/v1.0/servicePrincipals/{servicePrincipalId:D}/appRoleAssignedTo",
            "$select=id,resourceId,principalId,principalType,principalDisplayName,appRoleId",
            ["Application.Read.All"], _limits.MaximumAssignments);

        var origins = new Dictionary<Guid, List<ApplicationUserAssignmentOrigin>>();
        var assignmentIds = new HashSet<string>(StringComparer.Ordinal);
        var groupMembers = new Dictionary<Guid, Guid[]>();
        var ignoredServices = 0;
        var ignoredGroupMembers = 0;
        var totalOrigins = 0;

        foreach (var assignment in assignments)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // appRoleAssignment.id is an opaque string, NOT a GUID.
            var assignmentId = Text(assignment, "id", 512)!;
            if (!assignmentIds.Add(assignmentId))
                throw InvalidSource("The assignment collection contains duplicate identities.");
            if (GuidValue(assignment, "resourceId") != servicePrincipalId)
                throw InvalidSource("An assignment belongs to another application.");
            var principalId = GuidValue(assignment, "principalId");
            var principalType = Text(assignment, "principalType", 64);
            var roleId = GuidValue(assignment, "appRoleId", allowEmpty: true);

            if (principalType == "ServicePrincipal")
            {
                ignoredServices++;
                continue;
            }
            if (principalType is not ("User" or "Group"))
                throw InvalidSource("An assignment has an unsupported principal type.");

            var role = roleId == Guid.Empty
                ? new Role("Default application access", null, true, true)
                : roles.GetValueOrDefault(roleId)
                    ?? throw InvalidSource("An assigned application role is absent from its catalog.");
            if (!role.Enabled || !role.AcceptsUsers)
                throw Error(409, "role_not_usable",
                    "An assigned role is disabled or does not permit users. No provisioning preview was completed.");

            var origin = new ApplicationUserAssignmentOrigin(
                assignmentId, roleId, role.Name, role.Value,
                principalType == "Group" ? principalId : null,
                principalType == "Group"
                    ? Text(assignment, "principalDisplayName", 256, optional: true)
                    : null);
            if (principalType == "User")
            {
                AddOrigin(principalId, origin);
                continue;
            }

            if (!groupMembers.TryGetValue(principalId, out var members))
            {
                // Plain direct-members endpoint avoids an OData cast or advanced
                // query header dependency. Nested groups are deliberately NOT followed.
                var rows = await ReadCollection(
                    $"/v1.0/groups/{principalId:D}/members", "",
                    ["GroupMember.Read.All"], _limits.MaximumOrigins);
                var seenMembers = new HashSet<Guid>();
                var directUsers = new List<Guid>();
                foreach (var member in rows)
                {
                    var memberId = GuidValue(member, "id");
                    if (!seenMembers.Add(memberId))
                        throw InvalidSource("A group membership page contains duplicate identities.");
                    switch (Text(member, "@odata.type", 128))
                    {
                        case "#microsoft.graph.user":
                            directUsers.Add(memberId);
                            break;
                        case "#microsoft.graph.group":
                        case "#microsoft.graph.device":
                        case "#microsoft.graph.servicePrincipal":
                        case "#microsoft.graph.orgContact":
                            ignoredGroupMembers++;
                            break;
                        default:
                            throw InvalidSource("A group member has no recognized directory object type.");
                    }
                }
                members = directUsers.ToArray();
                groupMembers.Add(principalId, members);
            }
            foreach (var memberId in members) AddOrigin(memberId, origin);
        }

        var users = new List<ApplicationUserAssignedIdentity>();
        // Bounded OR filters avoid N+1 profile reads without requiring Graph
        // batch POSTs or expanding the existing governed transport contract.
        foreach (var chunk in origins.Keys.OrderBy(value => value).Chunk(15))
        {
            var requested = chunk.ToHashSet();
            var filter = string.Join(" or ", chunk.Select(value => $"id eq '{value:D}'"));
            var rows = await ReadCollection("/v1.0/users",
                "$filter=" + Uri.EscapeDataString(filter) +
                "&$select=id,displayName,mail,userPrincipalName,accountEnabled",
                ["User.Read.All"], chunk.Length + 1);
            var seen = new HashSet<Guid>();
            foreach (var row in rows)
            {
                var id = GuidValue(row, "id");
                if (!requested.Contains(id) || !seen.Add(id))
                    throw InvalidSource("A user profile escaped the requested identities or was duplicated.");
                users.Add(new(id,
                    Text(row, "displayName", 256)!,
                    Text(row, "mail", 320, optional: true),
                    Text(row, "userPrincipalName", 320, optional: true),
                    Boolean(row, "accountEnabled"),
                    origins[id].OrderBy(value => value.AssignmentId, StringComparer.Ordinal).ToArray()));
            }
            if (seen.Count != requested.Count)
                throw Error(409, "assigned_user_unavailable",
                    "An assigned user could not be read. This may reflect replication delay, deletion, or insufficient permission.");
        }

        await verifyAuthority(cancellationToken);
        return new(applicationId, servicePrincipalId, applicationName, applicationEnabled,
            assignmentRequired, started, DateTime.UtcNow, pageCount,
            ignoredServices, ignoredGroupMembers,
            users.OrderBy(user => user.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(user => user.ObjectId).ToArray());

        void AddOrigin(Guid userId, ApplicationUserAssignmentOrigin origin)
        {
            if (!origins.TryGetValue(userId, out var entries))
            {
                if (origins.Count >= _limits.MaximumUsers)
                    throw Limit("The preview user limit was exceeded.");
                entries = [];
                origins.Add(userId, entries);
            }
            if (entries.Any(value => value.AssignmentId == origin.AssignmentId)) return;
            if (++totalOrigins > _limits.MaximumOrigins)
                throw Limit("The preview assignment-origin limit was exceeded.");
            entries.Add(origin);
        }

        async Task<List<JsonElement>> ReadCollection(
            string path, string query, string[] permissions, int maximumItems)
        {
            ComplianceMicrosoftRuntimeRules.NormalizeRequiredPermissions(connection, permissions);
            Uri? next = new(connection.GraphRoot, path + (query.Length == 0 ? "" : "?" + query));
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var items = new List<JsonElement>();
            while (next is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ComplianceMicrosoftRuntimeRules.ValidateGraphUri(next, connection);
                if (!string.Equals(next.AbsolutePath, path, StringComparison.Ordinal) ||
                    !visited.Add(next.AbsoluteUri))
                    throw InvalidSource("A continuation escaped its collection or repeated a previously read page.");
                if (++pageCount > _limits.MaximumPages)
                    throw Limit("The preview page limit was exceeded.");

                await verifyAuthority(cancellationToken);
                var page = await pages.ReadAsync(connection, permissions, execution, next, cancellationToken);
                await verifyAuthority(cancellationToken);
                if (page.DeltaLink is not null)
                    throw InvalidSource("An assignment preview cannot consume a delta cursor.");
                if (items.Count + page.Items.Count > maximumItems)
                    throw Limit("A preview collection limit was exceeded.");
                foreach (var item in page.Items)
                {
                    if (item.ValueKind != JsonValueKind.Object)
                        throw InvalidSource("A directory page contains a non-object item.");
                    items.Add(item.Clone());
                }
                next = page.NextLink;
            }
            return items;
        }
    }

    private static JsonElement Property(JsonElement value, string name, bool optional = false)
    {
        if (value.ValueKind != JsonValueKind.Object) throw InvalidSource("A directory object is invalid.");
        var matches = value.EnumerateObject().Where(property => property.Name == name).ToArray();
        if (matches.Length > 1) throw InvalidSource($"Duplicate directory property: {name}.");
        if (matches.Length == 0)
        {
            if (optional) return default;
            throw InvalidSource($"Required directory property is missing: {name}.");
        }
        return matches[0].Value;
    }

    private static string? Text(JsonElement value, string name, int maximumLength, bool optional = false)
    {
        var property = Property(value, name, optional);
        if (optional && property.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        if (property.ValueKind != JsonValueKind.String) throw InvalidSource($"Invalid directory property: {name}.");
        var text = property.GetString()!;
        if (text.Length > maximumLength || text.Any(char.IsControl) ||
            (!optional && string.IsNullOrWhiteSpace(text)))
            throw InvalidSource($"Invalid directory property: {name}.");
        return optional && string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static Guid GuidValue(JsonElement value, string name, bool allowEmpty = false)
    {
        if (!Guid.TryParse(Text(value, name, 64), out var id) || (!allowEmpty && id == Guid.Empty))
            throw InvalidSource($"Invalid directory identity: {name}.");
        return id;
    }

    private static bool Boolean(JsonElement value, string name) => Property(value, name).ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw InvalidSource($"Required directory boolean is missing or invalid: {name}.")
    };

    private sealed record Role(string Name, string? Value, bool Enabled, bool AcceptsUsers);
    private static ApplicationUserDirectoryException InvalidSource(string message) =>
        Error(502, "invalid_source", message);
    private static ApplicationUserDirectoryException Limit(string message) => Error(422, "limit_exceeded", message);
    private static ApplicationUserDirectoryException Error(int status, string code, string message) =>
        new(status, "users.sync.preview." + code, message);
}
