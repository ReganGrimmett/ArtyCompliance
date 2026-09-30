using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record
    ComplianceDefenderOnboardingPackage(
        byte[] Content,
        string FileName,
        string Sha256,
        Guid EnrollmentId,
        DateTime ExpiresAtUtc);

internal sealed record
    ComplianceDefenderOnboardingManifest(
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
        string DefenderResourceApplicationId,
        string DefenderResourceDisplayName,
        IReadOnlyList<string> RequiredPermissions,
        IReadOnlyList<string> ProvisioningScopes,
        string PackageFingerprint,
        string PackageSignature,
        DateTime ExpiresAtUtc,
        string CompletionUri,
        string EnrollmentToken);

public sealed class
    ComplianceDefenderOnboardingPackageService
{
    /*
     * Microsoft first-party WindowsDefenderATP resource
     * application. The package still resolves the app-role ID
     * dynamically from the resource service principal.
     */
    public const string DefenderResourceApplicationId =
        "fc780465-2017-40d4-a0c5-307022471b92";

    public const string DefenderResourceDisplayName =
        "WindowsDefenderATP";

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

    public ComplianceDefenderOnboardingPackage Build(
        ComplianceDefenderConnectionEnrollmentIssue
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
                "A Defender onboarding package requires the one-time enrollment token and package signature.");
        }

        if (
            enrollment.ExpiresAtUtc <=
                DateTime.UtcNow)
        {
            throw new InvalidOperationException(
                "The Defender onboarding enrollment expired before its package could be generated.");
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
                "The Defender onboarding completion URI is invalid.");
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
                ComplianceDefenderConnectionEnrollmentRules
                    .RequiredMachinePermission,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The current Defender onboarding package supports exactly Machine.Read.All.");
        }

        var manifest =
            new ComplianceDefenderOnboardingManifest(
                SchemaVersion:
                    1,

                ConnectorType:
                    ComplianceDefenderConnectionEnrollmentRules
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

                DefenderResourceApplicationId:
                    DefenderResourceApplicationId,

                DefenderResourceDisplayName:
                    DefenderResourceDisplayName,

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
                "Connect-ArtyDefender.ps1",
                script);

            AddTextEntry(
                archive,
                "arty-defender-enrollment.json",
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
                "The Defender onboarding package was empty.");
        }

        var sha256 =
            Convert
                .ToHexString(
                    SHA256.HashData(
                        content))
                .ToLowerInvariant();

        var fileName =
            $"Arty_Defender_Onboarding_{enrollment.TargetOrganizationId:N}_{enrollment.EnrollmentId:N}.zip";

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
            $"Defender onboarding does not support cloud environment '{cloudEnvironment}'.");
    }

    private static string BuildReadme(
        ComplianceDefenderOnboardingManifest
            manifest)
    {
        return
            $"""
            Arty Microsoft Defender Onboarding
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

            Required Defender permission:
              {string.Join(", ", manifest.RequiredPermissions)}

            Package expires:
              {manifest.ExpiresAtUtc:O}

            Instructions
            ------------

            1. Open Windows PowerShell 5.1 or PowerShell 7.
            2. Change directory to this extracted package.
            3. Run:

                 .\Connect-ArtyDefender.ps1

            4. Sign in using an administrator of Microsoft tenant
               {manifest.DirectoryTenantId:D}.

            5. Review the permission information displayed by the
               script before confirming.

            The script does NOT create another App Registration,
            Enterprise Application, client secret, or certificate.

            It resolves the credential-bearing service principal for
            the ApplicationOAuth Client ID above and grants the required
            Microsoft Defender application permission to that principal.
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
                    'arty-defender-enrollment.json'

            if (
                -not (
                    Test-Path `
                        -LiteralPath $manifestPath `
                        -PathType Leaf
                )
            ) {
                throw 'arty-defender-enrollment.json was not found beside Connect-ArtyDefender.ps1.'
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
                throw 'Unsupported Arty Defender enrollment manifest version.'
            }

            if (
                [string]$manifest.connectorType -ne
                    'MicrosoftDefender'
            ) {
                throw 'This package is not a Microsoft Defender enrollment package.'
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

            $defenderResourceApplicationId =
                Require-Guid `
                    $manifest.defenderResourceApplicationId `
                    'DefenderResourceApplicationId'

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
                throw 'This Defender onboarding package has expired. Generate a new package in Arty.'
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
                throw 'The Defender onboarding package is missing its Arty enrollment capability.'
            }

            $requiredPermissions =
                @(
                    $manifest.requiredPermissions
                )

            if (
                $requiredPermissions.Count -ne
                    1 -or
                [string]$requiredPermissions[0] -ne
                    'Machine.Read.All'
            ) {
                throw 'The package requested an unexpected Microsoft Defender permission.'
            }

            Write-Output ''
            Write-Output 'Arty Microsoft Defender Onboarding'
            Write-Output '----------------------------------'
            Write-Output "Arty Organization: $targetOrganizationId"
            Write-Output "Microsoft Tenant: $directoryTenantId"
            Write-Output "ApplicationOAuth Client ID: $clientId"
            Write-Output "Approved synchronization source Service Principal: $servicePrincipalId"
            Write-Output "Cloud: $($manifest.cloudEnvironment)"
            Write-Output "Required Defender permission: Machine.Read.All"
            Write-Output "Package expires: $($expiresAtUtc.ToString('u'))"
            Write-Output ''

            $confirmation =
                Read-Host `
                    'Continue and grant Machine.Read.All to the service principal resolved for this ApplicationOAuth client? [Y/N]'

            if (
                $confirmation -notmatch
                    '^(?i:y|yes)$'
            ) {
                throw 'Microsoft Defender onboarding was cancelled by the administrator.'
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
                # synchronized. Defender execution instead uses the
                # credential-bearing ApplicationOAuth ClientId. Resolve
                # and bind that runtime principal from Microsoft Graph.
                $servicePrincipalId =
                    $observedServicePrincipalId

                $resourceFilter =
                    [Uri]::EscapeDataString(
                        "appId eq '$($defenderResourceApplicationId.ToString('D'))'"
                    )

                $resourceUri =
                    "$graphRoot/v1.0/servicePrincipals?`$filter=$resourceFilter&`$select=id,appId,displayName,accountEnabled,appRoles"

                $resourceResponse =
                    Invoke-MgGraphRequest `
                        -Method GET `
                        -Uri $resourceUri `
                        -OutputType PSObject

                $defenderServicePrincipal =
                    Get-SingleGraphValue `
                        -Response $resourceResponse `
                        -Description 'WindowsDefenderATP resource service principal'

                $observedResourceAppId =
                    Require-Guid `
                        $defenderServicePrincipal.appId `
                        'Observed Defender resource AppId'

                if (
                    $observedResourceAppId -ne
                        $defenderResourceApplicationId
                ) {
                    throw 'The discovered Defender resource application does not match the expected Microsoft resource.'
                }

                if (
                    $defenderServicePrincipal.accountEnabled -ne
                        $true
                ) {
                    throw 'The Microsoft Defender resource service principal is disabled.'
                }

                $machineReadRoles =
                    @(
                        $defenderServicePrincipal.appRoles |
                        Where-Object {
                            [string]$_.value -eq
                                'Machine.Read.All' -and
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
                    throw "Expected exactly one enabled Defender Machine.Read.All application role; found $($machineReadRoles.Count)."
                }

                $machineReadRoleId =
                    Require-Guid `
                        $machineReadRoles[0].id `
                        'Machine.Read.All appRoleId'

                $defenderResourceServicePrincipalId =
                    Require-Guid `
                        $defenderServicePrincipal.id `
                        'Defender resource ServicePrincipalId'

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
                                $defenderResourceServicePrincipalId -and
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
                    throw 'Multiple identical Defender Machine.Read.All app-role assignments were detected.'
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
                                $defenderResourceServicePrincipalId.ToString('D')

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
                                $defenderResourceServicePrincipalId -and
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
                    throw 'Microsoft Defender Machine.Read.All could not be verified on the existing Arty service principal.'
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
                                'Machine.Read.All'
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
                    throw "Arty returned unexpected Defender onboarding status '$($completion.status)'."
                }

                Write-Output ''
                Write-Output 'Microsoft Defender permission provisioning completed.'
                Write-Output "Tenant verified: $directoryTenantId"
                Write-Output "Arty service principal verified: $servicePrincipalId"
                Write-Output 'Defender permission verified: Machine.Read.All'
                Write-Output "Arty enrollment submitted: $enrollmentId"
                Write-Output ''
                Write-Output 'Return to Arty. Arty must perform its independent application-token and Defender API validation before the connection becomes Active.'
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