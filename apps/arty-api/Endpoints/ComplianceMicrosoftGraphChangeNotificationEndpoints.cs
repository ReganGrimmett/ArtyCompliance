using System.Text;
using System.Text.Json;
using Arty.Api.Services;
using Arty.Api.Services.ComplianceOperations.Microsoft;

namespace Arty.Api.Endpoints;

public static class
    ComplianceMicrosoftGraphChangeNotificationEndpoints
{
    private static readonly
        JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web)
            {
                PropertyNameCaseInsensitive =
                    true,

                MaxDepth =
                    32
            };

    public static void
        MapComplianceMicrosoftGraphChangeNotificationEndpoints(
            WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(
            app);

        app.MapPost(
                "/api/compliance-operations/events/microsoft-graph/{organizationId:guid}/{connectionId:guid}/{connectionVersionId:guid}",
                ReceiveAsync)
            /*
             * Microsoft Graph is an external callback authority.
             * Human bearer authorization is deliberately not used.
             * HMAC route authentication + Graph clientState validation
             * protects this boundary before tenant data is opened.
             */
            .AllowAnonymous();
    }

    private static async Task<IResult> ReceiveAsync(
        Guid organizationId,
        Guid connectionId,
        Guid connectionVersionId,
        HttpRequest request,
        ComplianceMicrosoftGraphChangeNotificationSecurity
            security,
        TenantDbContextResolver resolver,
        ComplianceEntraChangeNotificationQueueTenantService
            queue,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger =
            loggerFactory.CreateLogger(
                "ComplianceMicrosoftGraphChangeNotification");

        string routeSignature =
            request.Query[
                    "routeSignature"]
                .ToString();

        bool routeValid;

        try
        {
            routeValid =
                await security
                    .ValidateRouteSignatureAsync(
                        organizationId,
                        connectionId,
                        connectionVersionId,
                        routeSignature,
                        cancellationToken);
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Microsoft Graph callback route validation failed. FailureType={FailureType}.",
                exception.GetType().Name);

            return Results.NotFound();
        }

        if (!routeValid)
        {
            return Results.NotFound();
        }

        if (
            request.Query.TryGetValue(
                "validationToken",
                out var validationValues))
        {
            try
            {
                var validationToken =
                    ComplianceMicrosoftGraphChangeNotificationRules
                        .NormalizeValidationToken(
                            validationValues.ToString());

                return Results.Text(
                    validationToken,
                    "text/plain",
                    Encoding.UTF8,
                    StatusCodes.Status200OK);
            }
            catch (InvalidOperationException)
            {
                return Results.BadRequest();
            }
        }

        /*
         * Keep the externally supplied JSON boundary bounded. Normal
         * Graph notification batches are far below this limit.
         */
        if (
            request.ContentLength.HasValue &&
            request.ContentLength.Value >
                1024 * 1024)
        {
            return Results.StatusCode(
                StatusCodes.Status202Accepted);
        }

        ComplianceMicrosoftGraphChangeNotificationCollection?
            envelope;

        try
        {
            envelope =
                await JsonSerializer.DeserializeAsync<
                    ComplianceMicrosoftGraphChangeNotificationCollection>(
                        request.Body,
                        JsonOptions,
                        cancellationToken);
        }
        catch (JsonException)
        {
            /*
             * Do not disclose validation behavior to arbitrary callback
             * senders and do not invite Graph retry storms for malformed
             * notification bodies.
             */
            return Results.StatusCode(
                StatusCodes.Status202Accepted);
        }

        if (
            envelope is null ||
            envelope.Value.Count == 0)
        {
            return Results.StatusCode(
                StatusCodes.Status202Accepted);
        }

        string expectedClientState;

        try
        {
            expectedClientState =
                await security
                    .CreateClientStateAsync(
                        organizationId,
                        connectionId,
                        connectionVersionId,
                        cancellationToken);
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Microsoft Graph callback client-state authority is unavailable. FailureType={FailureType}.",
                exception.GetType().Name);

            return Results.StatusCode(
                StatusCodes.Status202Accepted);
        }

        var authenticated =
            envelope.Value
                .Where(
                    notification =>
                        ComplianceMicrosoftGraphChangeNotificationSecurity
                            .FixedTimeOpaqueEquals(
                                expectedClientState,
                                notification.ClientState))
                .ToArray();

        if (authenticated.Length == 0)
        {
            logger.LogWarning(
                "Microsoft Graph callback contained no authenticated notifications.");

            return Results.StatusCode(
                StatusCodes.Status202Accepted);
        }

        try
        {
            /*
             * STEP240DI2A_ANONYMOUS_CALLBACK_TRUSTED_AUTHORITY
             *
             * This endpoint never constructs an ActiveSecurityContext.
             * Physical tenant database selection remains behind the
             * established non-bootstrapping trusted-maintenance resolver.
             */
            await using var tenantDb =
                await resolver
                    .CreateForTrustedMaintenanceAsync(
                        organizationId,
                        cancellationToken);

            var result =
                await queue.QueueAsync(
                    tenantDb,
                    organizationId,
                    connectionId,
                    connectionVersionId,
                    authenticated,
                    DateTime.UtcNow,
                    cancellationToken);

            logger.LogInformation(
                "Microsoft Graph notifications accepted. Organization={OrganizationId}, Received={Received}, Queued={Queued}, Duplicates={Duplicates}, Ignored={Ignored}.",
                organizationId,
                result.Received,
                result.Queued,
                result.Duplicates,
                result.Ignored);
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            /*
             * The callback does not expose connection, authority,
             * credential, or inventory errors to the remote sender.
             */
            logger.LogWarning(
                "Microsoft Graph notification persistence failed. Organization={OrganizationId}, FailureType={FailureType}.",
                organizationId,
                exception.GetType().Name);
        }

        return Results.StatusCode(
            StatusCodes.Status202Accepted);
    }
}