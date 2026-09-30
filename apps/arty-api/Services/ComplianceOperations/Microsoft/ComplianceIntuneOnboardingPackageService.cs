using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

/*
 * STEP240QC1B_INTUNE_GOVERNED_ONBOARDING_PACKAGE
 *
 * Generates the short-lived, organization-bound Microsoft Intune
 * onboarding package. The package grants the approved Arty
 * ApplicationOAuth service principal the Microsoft Graph application
 * role required for Intune managed-device and discovered-software
 * collection. No Microsoft runtime credential material is packaged.
 */

public sealed record
    ComplianceIntuneOnboardingPackage(
        byte[] Content,
        string FileName,
        string Sha256,
        Guid EnrollmentId,
        DateTime ExpiresAtUtc);

internal sealed record
    ComplianceIntuneOnboardingManifest(
        int SchemaVersion,
        string ConnectorType,
        Guid ArtyInstanceId,
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid IdentityProviderId,
        Guid EnterpriseApplicationId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid ServicePrincipalId,
        Guid SourceConnectionId,
        Guid SourceConnectionVersionId,
        string CloudEnvironment,
        string GraphEnvironment,
        string GraphBaseUri,
        string GraphResourceApplicationId,
        string GraphResourceDisplayName,
        IReadOnlyList<string> RequiredPermissions,
        IReadOnlyList<string> ProvisioningScopes,
        string PackageFingerprint,
        string PackageSignature,
        DateTime ExpiresAtUtc,
        string CompletionUri,
        string EnrollmentToken);

public sealed class
    ComplianceIntuneOnboardingPackageService
{
    /*
     * Microsoft first-party Microsoft Graph resource
     * application. The package still resolves the app-role ID
     * dynamically from the resource service principal.
     */
    public const string GraphResourceApplicationId =
        "00000003-0000-0000-c000-000000000000";

    public const string GraphResourceDisplayName =
        "Microsoft Graph";

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web)
            {
                WriteIndented =
                    true
            };

    private static readonly UTF8Encoding
        Utf8NoBom =
            new(false);

    public ComplianceIntuneOnboardingPackage Build(
        ComplianceIntuneConnectionEnrollmentIssue
            issue)
    {
        ArgumentNullException.ThrowIfNull(
            issue);

        var enrollment =
            issue.Enrollment;

        if (
            string.IsNullOrWhiteSpace(
                issue.EnrollmentToken) ||
            string.IsNullOrWhiteSpace(
                issue.PackageSignature))
        {
            throw new InvalidOperationException(
                "A Intune onboarding package requires the one-time enrollment token and package signature.");
        }

        if (
            enrollment.ExpiresAtUtc <=
                DateTime.UtcNow)
        {
            throw new InvalidOperationException(
                "The Intune onboarding enrollment expired before its package could be generated.");
        }

        if (
            !Uri.TryCreate(
                issue.CompletionUri,
                UriKind.Absolute,
                out var completionUri) ||
            !string.Equals(
                completionUri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(
                completionUri.UserInfo) ||
            !string.IsNullOrEmpty(
                completionUri.Fragment))
        {
            throw new InvalidOperationException(
                "The Intune onboarding completion URI is invalid.");
        }

        var graph =
            ResolveGraph(
                enrollment.CloudEnvironment);

        var permissions =
            enrollment.RequiredPermissions
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (
            permissions.Length !=
                1 ||
            !string.Equals(
                permissions[0],
                ComplianceIntuneConnectionEnrollmentRules
                    .RequiredManagedDevicesPermission,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The current Intune onboarding package supports exactly DeviceManagementManagedDevices.Read.All.");
        }

        var manifest =
            new ComplianceIntuneOnboardingManifest(
                SchemaVersion:
                    1,

                ConnectorType:
                    ComplianceIntuneConnectionEnrollmentRules
                        .ConnectorType,

                ArtyInstanceId:
                    enrollment.ArtyInstanceId,

                TargetOrganizationId:
                    enrollment.TargetOrganizationId,

                EnrollmentId:
                    enrollment.EnrollmentId,

                IdentityProviderId:
                    enrollment.IdentityProviderId,

                EnterpriseApplicationId:
                    enrollment.EnterpriseApplicationId,

                DirectoryTenantId:
                    enrollment.DirectoryTenantId,

                ClientId:
                    enrollment.ClientId,

                ServicePrincipalId:
                    enrollment.ServicePrincipalId,

                SourceConnectionId:
                    enrollment.SourceConnectionId,

                SourceConnectionVersionId:
                    enrollment.SourceConnectionVersionId,

                CloudEnvironment:
                    enrollment.CloudEnvironment,

                GraphEnvironment:
                    graph.Environment,

                GraphBaseUri:
                    graph.BaseUri,

                GraphResourceApplicationId:
                    GraphResourceApplicationId,

                GraphResourceDisplayName:
                    GraphResourceDisplayName,

                RequiredPermissions:
                    permissions,

                ProvisioningScopes:
                    new[]
                    {
                        "Application.Read.All",
                        "AppRoleAssignment.ReadWrite.All"
                    },

                PackageFingerprint:
                    enrollment.PackageFingerprint,

                PackageSignature:
                    issue.PackageSignature,

                ExpiresAtUtc:
                    enrollment.ExpiresAtUtc,

                CompletionUri:
                    issue.CompletionUri,

                EnrollmentToken:
                    issue.EnrollmentToken);

        var manifestJson =
            JsonSerializer.Serialize(
                manifest,
                JsonOptions);

        var script =
            BuildPowerShell();

        var readme =
            BuildReadme(
                manifest);

        using var buffer =
            new MemoryStream();

        using (
            var archive =
                new ZipArchive(
                    buffer,
                    ZipArchiveMode.Create,
                    leaveOpen:
                        true))
        {
            AddTextEntry(
                archive,
                "Connect-ArtyIntune.ps1",
                script);

            AddTextEntry(
                archive,
                "arty-intune-enrollment.json",
                manifestJson);

            AddTextEntry(
                archive,
                "README.txt",
                readme);
        }

        var content =
            buffer.ToArray();

        if (
            content.Length ==
                0)
        {
            throw new InvalidOperationException(
                "The Intune onboarding package was empty.");
        }

        var sha256 =
            Convert
                .ToHexString(
                    SHA256.HashData(
                        content))
                .ToLowerInvariant();

        var fileName =
            $"Arty_Intune_Onboarding_{enrollment.TargetOrganizationId:N}_{enrollment.EnrollmentId:N}.zip";

        return new(
            content,
            fileName,
            sha256,
            enrollment.EnrollmentId,
            enrollment.ExpiresAtUtc);
    }

    private static void AddTextEntry(
        ZipArchive archive,
        string name,
        string content)
    {
        var entry =
            archive.CreateEntry(
                name,
                CompressionLevel.Optimal);

        entry.LastWriteTime =
            new DateTimeOffset(
                1980,
                1,
                1,
                0,
                0,
                0,
                TimeSpan.Zero);

        using var stream =
            entry.Open();

        using var writer =
            new StreamWriter(
                stream,
                Utf8NoBom,
                bufferSize:
                    4096,
                leaveOpen:
                    false);

        writer.NewLine =
            "\n";

        writer.Write(
            content);
    }

    private static (
        string Environment,
        string BaseUri
        ) ResolveGraph(
            string cloudEnvironment)
    {
        if (
            string.Equals(
                cloudEnvironment,
                "Commercial",
                StringComparison.Ordinal) ||
            string.Equals(
                cloudEnvironment,
                "GCC",
                StringComparison.Ordinal))
        {
            return (
                "Global",
                "https://graph.microsoft.com"
            );
        }

        if (
            string.Equals(
                cloudEnvironment,
                "GCCHigh",
                StringComparison.Ordinal))
        {
            return (
                "USGov",
                "https://graph.microsoft.us"
            );
        }

        throw new InvalidOperationException(
            $"Intune onboarding does not support cloud environment '{cloudEnvironment}'.");
    }

    private static string BuildReadme(
        ComplianceIntuneOnboardingManifest
            manifest)
    {
        return
            $"""
            Arty Microsoft Intune Onboarding
            ==================================

            Organization:
              {manifest.TargetOrganizationId:D}

            Microsoft Directory Tenant:
              {manifest.DirectoryTenantId:D}

            ApplicationOAuth execution Client:
              {manifest.ClientId:D}

            Approved synchronization source Service Principal:
              {manifest.ServicePrincipalId:D}

            Cloud:
              {manifest.CloudEnvironment}

            Required Intune permission:
              {string.Join(", ", manifest.RequiredPermissions)}

            Package expires:
              {manifest.ExpiresAtUtc:O}

            Instructions
            ------------

            1. Open Windows PowerShell 5.1 or PowerShell 7.
            2. Change directory to this extracted package.
            3. Run:

                 .\Connect-ArtyIntune.ps1

            4. Sign in using an administrator of Microsoft tenant
               {manifest.DirectoryTenantId:D}.

            5. Review the permission information displayed by the
               script before confirming.

            The script does NOT create another App Registration,
            Enterprise Application, client secret, or certificate.

            It resolves the credential-bearing service principal for
            the ApplicationOAuth Client ID above and grants the required
            Microsoft Intune application permission to that principal.
            The synchronization source service principal is preserved as
            source provenance and may be a different Microsoft object.

            Microsoft Graph delegated permissions used only by the
            interactive administrator during onboarding:

              Application.Read.All
              AppRoleAssignment.ReadWrite.All

            The package contains a short-lived one-time Arty
            enrollment capability. Protect it like a temporary
            administrative credential and delete the package after
            onboarding completes.

            If Microsoft.Graph.Authentication is not installed,
            the script will ask whether it may install that module
            for the current Windows user from PowerShell Gallery.
            """;
    }

    private static string BuildPowerShell()
    {
        return
            """
            #Requires -Version 5.1

            [CmdletBinding()]
            param(
                [switch]$InstallDependencies
            )

            Set-StrictMode -Version Latest
            $ErrorActionPreference = 'Stop'
            $ProgressPreference = 'SilentlyContinue'

            $packageRoot =
                Split-Path `
                    -Parent `
                    $MyInvocation.MyCommand.Path

            $manifestPath =
                Join-Path `
                    $packageRoot `
                    'arty-intune-enrollment.json'

            if (
                -not (
                    Test-Path `
                        -LiteralPath $manifestPath `
                        -PathType Leaf
                )
            ) {
                throw 'arty-intune-enrollment.json was not found beside Connect-ArtyIntune.ps1.'
            }

            $manifest =
                Get-Content `
                    -LiteralPath $manifestPath `
                    -Raw `
                    -Encoding UTF8 |
                ConvertFrom-Json

            function Require-Guid {
                param(
                    [Parameter(Mandatory)]
                    [object]$Value,

                    [Parameter(Mandatory)]
                    [string]$Name
                )

                $parsed =
                    [Guid]::Empty

                if (
                    -not [Guid]::TryParse(
                        [string]$Value,
                        [ref]$parsed
                    ) -or
                    $parsed -eq
                        [Guid]::Empty
                ) {
                    throw "$Name must contain a non-empty GUID."
                }

                return $parsed
            }

            function Require-HttpsUri {
                param(
                    [Parameter(Mandatory)]
                    [object]$Value,

                    [Parameter(Mandatory)]
                    [string]$Name
                )

                $uri =
                    $null

                if (
                    -not [Uri]::TryCreate(
                        [string]$Value,
                        [UriKind]::Absolute,
                        [ref]$uri
                    ) -or
                    $uri.Scheme -ne
                        'https' -or
                    -not [string]::IsNullOrEmpty(
                        $uri.UserInfo
                    )
                ) {
                    throw "$Name must be an absolute HTTPS URI without embedded credentials."
                }

                return $uri
            }

            function Get-SingleGraphValue {
                param(
                    [Parameter(Mandatory)]
                    [object]$Response,

                    [Parameter(Mandatory)]
                    [string]$Description
                )

                $values =
                    @(
                        $Response.value
                    )

                if ($values.Count -ne 1) {
                    throw "Expected exactly one $Description; found $($values.Count)."
                }

                return $values[0]
            }

            function Ensure-GraphAuthenticationModule {
                $available =
                    Get-Module `
                        -ListAvailable `
                        -Name Microsoft.Graph.Authentication |
                    Sort-Object Version -Descending |
                    Select-Object -First 1

                if ($null -ne $available) {
                    return
                }

                $install =
                    $InstallDependencies.IsPresent

                if (-not $install) {
                    $answer =
                        Read-Host `
                            'Microsoft.Graph.Authentication is required. Install it for the current user from PowerShell Gallery now? [Y/N]'

                    $install =
                        $answer -match
                            '^(?i:y|yes)$'
                }

                if (-not $install) {
                    throw 'Microsoft.Graph.Authentication is required. Install it with: Install-Module Microsoft.Graph.Authentication -Scope CurrentUser'
                }

                Install-Module `
                    Microsoft.Graph.Authentication `
                    -Scope CurrentUser `
                    -Repository PSGallery `
                    -Force `
                    -AllowClobber
            }

            if (
                [int]$manifest.schemaVersion -ne
                    1
            ) {
                throw 'Unsupported Arty Intune enrollment manifest version.'
            }

            if (
                [string]$manifest.connectorType -ne
                    'MicrosoftIntune'
            ) {
                throw 'This package is not a Microsoft Intune enrollment package.'
            }

            $artyInstanceId =
                Require-Guid `
                    $manifest.artyInstanceId `
                    'ArtyInstanceId'

            $targetOrganizationId =
                Require-Guid `
                    $manifest.targetOrganizationId `
                    'TargetOrganizationId'

            $enrollmentId =
                Require-Guid `
                    $manifest.enrollmentId `
                    'EnrollmentId'

            $directoryTenantId =
                Require-Guid `
                    $manifest.directoryTenantId `
                    'DirectoryTenantId'

            $clientId =
                Require-Guid `
                    $manifest.clientId `
                    'ClientId'

            $enterpriseApplicationId =
                Require-Guid `
                    $manifest.enterpriseApplicationId `
                    'EnterpriseApplicationId'

            $servicePrincipalId =
                Require-Guid `
                    $manifest.servicePrincipalId `
                    'ServicePrincipalId'

            $graphResourceApplicationId =
                Require-Guid `
                    $manifest.graphResourceApplicationId `
                    'GraphResourceApplicationId'

            $completionUri =
                Require-HttpsUri `
                    $manifest.completionUri `
                    'CompletionUri'

            $graphBaseUri =
                Require-HttpsUri `
                    $manifest.graphBaseUri `
                    'GraphBaseUri'

            $expiresAtUtc =
                [DateTimeOffset]::Parse(
                    [string]$manifest.expiresAtUtc,
                    [System.Globalization.CultureInfo]::InvariantCulture
                )

            if (
                $expiresAtUtc -le
                    [DateTimeOffset]::UtcNow
            ) {
                throw 'This Intune onboarding package has expired. Generate a new package in Arty.'
            }

            if (
                [string]::IsNullOrWhiteSpace(
                    [string]$manifest.enrollmentToken
                ) -or
                [string]::IsNullOrWhiteSpace(
                    [string]$manifest.packageFingerprint
                ) -or
                [string]::IsNullOrWhiteSpace(
                    [string]$manifest.packageSignature
                )
            ) {
                throw 'The Intune onboarding package is missing its Arty enrollment capability.'
            }

            $requiredPermissions =
                @(
                    $manifest.requiredPermissions
                )

            if (
                $requiredPermissions.Count -ne
                    1 -or
                [string]$requiredPermissions[0] -ne
                    'DeviceManagementManagedDevices.Read.All'
            ) {
                throw 'The package requested an unexpected Microsoft Intune permission.'
            }

            Write-Output ''
            Write-Output 'Arty Microsoft Intune Onboarding'
            Write-Output '----------------------------------'
            Write-Output "Arty Organization: $targetOrganizationId"
            Write-Output "Microsoft Tenant: $directoryTenantId"
            Write-Output "ApplicationOAuth Client ID: $clientId"
            Write-Output "Approved synchronization source Service Principal: $servicePrincipalId"
            Write-Output "Cloud: $($manifest.cloudEnvironment)"
            Write-Output "Required Intune permission: DeviceManagementManagedDevices.Read.All"
            Write-Output "Package expires: $($expiresAtUtc.ToString('u'))"
            Write-Output ''

            $confirmation =
                Read-Host `
                    'Continue and grant DeviceManagementManagedDevices.Read.All to the service principal resolved for this ApplicationOAuth client? [Y/N]'

            if (
                $confirmation -notmatch
                    '^(?i:y|yes)$'
            ) {
                throw 'Microsoft Intune onboarding was cancelled by the administrator.'
            }

            Ensure-GraphAuthenticationModule

            Import-Module `
                Microsoft.Graph.Authentication `
                -ErrorAction Stop

            $connected =
                $false

            try {
                Connect-MgGraph `
                    -TenantId $directoryTenantId `
                    -Scopes @(
                        'Application.Read.All'
                        'AppRoleAssignment.ReadWrite.All'
                    ) `
                    -Environment ([string]$manifest.graphEnvironment) `
                    -ContextScope Process `
                    -NoWelcome

                $connected =
                    $true

                $context =
                    Get-MgContext

                if ($null -eq $context) {
                    throw 'Microsoft Graph authentication did not return a context.'
                }

                $authenticatedTenantId =
                    Require-Guid `
                        $context.TenantId `
                        'Authenticated Microsoft tenant'

                if (
                    $authenticatedTenantId -ne
                        $directoryTenantId
                ) {
                    throw "Signed-in Microsoft tenant '$authenticatedTenantId' does not match package tenant '$directoryTenantId'."
                }

                $graphRoot =
                    $graphBaseUri.AbsoluteUri.TrimEnd('/')

                $clientFilter =
                    [Uri]::EscapeDataString(
                        "appId eq '$($clientId.ToString('D'))'"
                    )

                $clientUri =
                    "$graphRoot/v1.0/servicePrincipals?`$filter=$clientFilter&`$select=id,appId,displayName,accountEnabled"

                $clientResponse =
                    Invoke-MgGraphRequest `
                        -Method GET `
                        -Uri $clientUri `
                        -OutputType PSObject

                $clientServicePrincipal =
                    Get-SingleGraphValue `
                        -Response $clientResponse `
                        -Description 'ApplicationOAuth service principal'

                $observedClientId =
                    Require-Guid `
                        $clientServicePrincipal.appId `
                        'Observed Arty ClientId'

                $observedServicePrincipalId =
                    Require-Guid `
                        $clientServicePrincipal.id `
                        'Observed ApplicationOAuth ServicePrincipalId'

                if (
                    $observedClientId -ne
                        $clientId
                ) {
                    throw 'The ApplicationOAuth client resolved from Microsoft Graph does not match this organization-bound onboarding package.'
                }

                if (
                    $clientServicePrincipal.accountEnabled -ne
                        $true
                ) {
                    throw 'The ApplicationOAuth service principal is disabled.'
                }

                # The synchronization source service principal identifies
                # the Enterprise Application whose assignments are being
                # synchronized. Intune execution instead uses the
                # credential-bearing ApplicationOAuth ClientId. Resolve
                # and bind that runtime principal from Microsoft Graph.
                $servicePrincipalId =
                    $observedServicePrincipalId

                $resourceFilter =
                    [Uri]::EscapeDataString(
                        "appId eq '$($graphResourceApplicationId.ToString('D'))'"
                    )

                $resourceUri =
                    "$graphRoot/v1.0/servicePrincipals?`$filter=$resourceFilter&`$select=id,appId,displayName,accountEnabled,appRoles"

                $resourceResponse =
                    Invoke-MgGraphRequest `
                        -Method GET `
                        -Uri $resourceUri `
                        -OutputType PSObject

                $intuneServicePrincipal =
                    Get-SingleGraphValue `
                        -Response $resourceResponse `
                        -Description 'Microsoft Graph resource service principal'

                $observedResourceAppId =
                    Require-Guid `
                        $intuneServicePrincipal.appId `
                        'Observed Intune resource AppId'

                if (
                    $observedResourceAppId -ne
                        $graphResourceApplicationId
                ) {
                    throw 'The discovered Intune resource application does not match the expected Microsoft resource.'
                }

                if (
                    $intuneServicePrincipal.accountEnabled -ne
                        $true
                ) {
                    throw 'The Microsoft Intune resource service principal is disabled.'
                }

                $machineReadRoles =
                    @(
                        $intuneServicePrincipal.appRoles |
                        Where-Object {
                            [string]$_.value -eq
                                'DeviceManagementManagedDevices.Read.All' -and
                            $_.isEnabled -eq
                                $true -and
                            @(
                                $_.allowedMemberTypes
                            ) -contains
                                'Application'
                        }
                    )

                if (
                    $machineReadRoles.Count -ne
                        1
                ) {
                    throw "Expected exactly one enabled Intune DeviceManagementManagedDevices.Read.All application role; found $($machineReadRoles.Count)."
                }

                $machineReadRoleId =
                    Require-Guid `
                        $machineReadRoles[0].id `
                        'DeviceManagementManagedDevices.Read.All appRoleId'

                $graphResourceServicePrincipalId =
                    Require-Guid `
                        $intuneServicePrincipal.id `
                        'Intune resource ServicePrincipalId'

                $assignmentsUri =
                    "$graphRoot/v1.0/servicePrincipals/$($servicePrincipalId.ToString('D'))/appRoleAssignments"

                $assignmentResponse =
                    Invoke-MgGraphRequest `
                        -Method GET `
                        -Uri $assignmentsUri `
                        -OutputType PSObject

                $existingAssignments =
                    @(
                        $assignmentResponse.value |
                        Where-Object {
                            (
                                Require-Guid `
                                    $_.resourceId `
                                    'Existing assignment ResourceId'
                            ) -eq
                                $graphResourceServicePrincipalId -and
                            (
                                Require-Guid `
                                    $_.appRoleId `
                                    'Existing assignment AppRoleId'
                            ) -eq
                                $machineReadRoleId
                        }
                    )

                if (
                    $existingAssignments.Count -gt
                        1
                ) {
                    throw 'Multiple identical Intune DeviceManagementManagedDevices.Read.All app-role assignments were detected.'
                }

                if (
                    $existingAssignments.Count -eq
                        0
                ) {
                    $assignmentBody =
                        @{
                            principalId =
                                $servicePrincipalId.ToString('D')

                            resourceId =
                                $graphResourceServicePrincipalId.ToString('D')

                            appRoleId =
                                $machineReadRoleId.ToString('D')
                        } |
                        ConvertTo-Json `
                            -Compress

                    Invoke-MgGraphRequest `
                        -Method POST `
                        -Uri $assignmentsUri `
                        -Body $assignmentBody `
                        -ContentType 'application/json' `
                        -OutputType PSObject |
                    Out-Null
                }

                $verifiedResponse =
                    Invoke-MgGraphRequest `
                        -Method GET `
                        -Uri $assignmentsUri `
                        -OutputType PSObject

                $verifiedAssignments =
                    @(
                        $verifiedResponse.value |
                        Where-Object {
                            (
                                Require-Guid `
                                    $_.resourceId `
                                    'Verified assignment ResourceId'
                            ) -eq
                                $graphResourceServicePrincipalId -and
                            (
                                Require-Guid `
                                    $_.appRoleId `
                                    'Verified assignment AppRoleId'
                            ) -eq
                                $machineReadRoleId
                        }
                    )

                if (
                    $verifiedAssignments.Count -ne
                        1
                ) {
                    throw 'Microsoft Intune DeviceManagementManagedDevices.Read.All could not be verified on the existing Arty service principal.'
                }

                $completionBody =
                    @{
                        enrollmentToken =
                            [string]$manifest.enrollmentToken

                        artyInstanceId =
                            $artyInstanceId.ToString('D')

                        directoryTenantId =
                            $directoryTenantId.ToString('D')

                        clientId =
                            $clientId.ToString('D')

                        enterpriseApplicationId =
                            $enterpriseApplicationId.ToString('D')

                        servicePrincipalId =
                            $servicePrincipalId.ToString('D')

                        cloudEnvironment =
                            [string]$manifest.cloudEnvironment

                        packageFingerprint =
                            [string]$manifest.packageFingerprint

                        expiresAtUtc =
                            $expiresAtUtc.UtcDateTime.ToString('O')

                        packageSignature =
                            [string]$manifest.packageSignature

                        grantedPermissions =
                            @(
                                'DeviceManagementManagedDevices.Read.All'
                            )
                    } |
                    ConvertTo-Json `
                        -Depth 8

                $completion =
                    Invoke-RestMethod `
                        -Method POST `
                        -Uri $completionUri.AbsoluteUri `
                        -ContentType 'application/json' `
                        -Body $completionBody `
                        -TimeoutSec 60

                if (
                    [string]$completion.status -ne
                        'Submitted'
                ) {
                    throw "Arty returned unexpected Intune onboarding status '$($completion.status)'."
                }

                Write-Output ''
                Write-Output 'Microsoft Intune permission provisioning completed.'
                Write-Output "Tenant verified: $directoryTenantId"
                Write-Output "Arty service principal verified: $servicePrincipalId"
                Write-Output 'Intune permission verified: DeviceManagementManagedDevices.Read.All'
                Write-Output "Arty enrollment submitted: $enrollmentId"
                Write-Output ''
                Write-Output 'Return to Arty. Arty must perform its independent application-token and Intune API validation before the connection becomes Active.'
            }
            finally {
                if ($connected) {
                    Disconnect-MgGraph `
                        -ErrorAction SilentlyContinue |
                    Out-Null
                }
            }
            """;
    }
}