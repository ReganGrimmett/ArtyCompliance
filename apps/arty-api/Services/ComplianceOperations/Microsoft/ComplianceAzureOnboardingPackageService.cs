using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

/*
 * STEP240RCB_AZURE_GOVERNED_ONBOARDING_PACKAGE
 *
 * No Microsoft client secret, secretref, private key, certificate,
 * ARM token, or other runtime credential is packaged.
 */
public sealed record
    ComplianceAzureOnboardingPackage(
        byte[] Content,
        string FileName,
        string Sha256,
        Guid EnrollmentId,
        DateTime ExpiresAtUtc);

internal sealed record
    ComplianceAzureOnboardingManifest(
        int SchemaVersion,
        string ConnectorType,
        Guid ArtyInstanceId,
        Guid TargetOrganizationId,
        Guid EnrollmentId,
        Guid IdentityProviderId,
        Guid EnterpriseApplicationId,
        Guid DirectoryTenantId,
        Guid ClientId,
        Guid SourceServicePrincipalId,
        Guid SourceConnectionId,
        Guid SourceConnectionVersionId,
        string CloudEnvironment,
        string AzureEnvironment,
        string ArmBaseUri,
        Guid ReaderRoleDefinitionId,
        string ReaderRoleDisplayName,
        IReadOnlyList<string> RequiredActions,
        int MaximumSubscriptions,
        string PackageFingerprint,
        string PackageSignature,
        DateTime ExpiresAtUtc,
        string CompletionUri,
        string EnrollmentToken);

public sealed class
    ComplianceAzureOnboardingPackageService
{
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

    public ComplianceAzureOnboardingPackage Build(
        ComplianceAzureConnectionEnrollmentIssue issue)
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
                "Azure onboarding requires its one-time enrollment capability and package signature.");
        }

        if (
            enrollment.ExpiresAtUtc <=
                DateTime.UtcNow)
        {
            throw new InvalidOperationException(
                "The Azure onboarding enrollment expired before package generation.");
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
                "The Azure onboarding completion URI is invalid.");
        }

        var cloud =
            ResolveCloud(
                enrollment.CloudEnvironment);

        var required =
            enrollment.RequiredActions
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

        var expected =
            ComplianceAzureConnectionEnrollmentRules
                .RequiredActions
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (
            required.Length !=
                expected.Length ||
            !expected.All(
                value =>
                    required.Contains(
                        value,
                        StringComparer.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "Azure onboarding must retain exactly the canonical resource and role-assignment read actions.");
        }

        var manifest =
            new ComplianceAzureOnboardingManifest(
                1,
                ComplianceAzureConnectionEnrollmentRules
                    .ConnectorType,
                enrollment.ArtyInstanceId,
                enrollment.TargetOrganizationId,
                enrollment.EnrollmentId,
                enrollment.IdentityProviderId,
                enrollment.EnterpriseApplicationId,
                enrollment.DirectoryTenantId,
                enrollment.ClientId,
                enrollment.ServicePrincipalId,
                enrollment.SourceConnectionId,
                enrollment.SourceConnectionVersionId,
                enrollment.CloudEnvironment,
                cloud.AzureEnvironment,
                cloud.ArmBaseUri,
                Guid.Parse(
                    ComplianceAzureConnectionEnrollmentRules
                        .ReaderRoleDefinitionId),
                ComplianceAzureConnectionEnrollmentRules
                    .ReaderRoleDisplayName,
                required,
                ComplianceAzureConnectionEnrollmentRules
                    .MaximumSubscriptions,
                enrollment.PackageFingerprint,
                issue.PackageSignature,
                enrollment.ExpiresAtUtc,
                issue.CompletionUri,
                issue.EnrollmentToken);

        var manifestJson =
            JsonSerializer.Serialize(
                manifest,
                JsonOptions);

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
                "Connect-ArtyAzure.ps1",
                BuildPowerShell());

            AddTextEntry(
                archive,
                "arty-azure-enrollment.json",
                manifestJson);

            AddTextEntry(
                archive,
                "README.txt",
                BuildReadme(
                    manifest));
        }

        var content =
            buffer.ToArray();

        if (content.Length == 0)
        {
            throw new InvalidOperationException(
                "The Azure onboarding package was empty.");
        }

        var sha256 =
            Convert
                .ToHexString(
                    SHA256.HashData(
                        content))
                .ToLowerInvariant();

        return new(
            content,
            $"Arty_Azure_Onboarding_{enrollment.TargetOrganizationId:N}_{enrollment.EnrollmentId:N}.zip",
            sha256,
            enrollment.EnrollmentId,
            enrollment.ExpiresAtUtc);
    }

    private static (
        string AzureEnvironment,
        string ArmBaseUri
        ) ResolveCloud(
            string cloudEnvironment) =>
        cloudEnvironment switch
        {
            "Commercial" or "GCC" =>
                (
                    "AzureCloud",
                    "https://management.azure.com"
                ),

            "GCCHigh" =>
                (
                    "AzureUSGovernment",
                    "https://management.usgovcloudapi.net"
                ),

            _ =>
                throw new InvalidOperationException(
                    $"Azure onboarding does not support cloud '{cloudEnvironment}'.")
        };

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
                4096,
                false);

        writer.NewLine =
            "\n";

        writer.Write(
            content);
    }

    private static string BuildReadme(
        ComplianceAzureOnboardingManifest manifest) =>
        $"""
        Arty Microsoft Azure Onboarding
        ================================

        Organization:
          {manifest.TargetOrganizationId:D}

        Directory tenant:
          {manifest.DirectoryTenantId:D}

        ApplicationOAuth Client ID:
          {manifest.ClientId:D}

        Source-provenance service principal:
          {manifest.SourceServicePrincipalId:D}

        Azure runtime authorization:
          Reader ({manifest.ReaderRoleDefinitionId:D})

        Instructions
        ------------
        1. Extract this ZIP.
        2. Open Windows PowerShell 5.1 or PowerShell 7.
        3. Run:

             .\Connect-ArtyAzure.ps1

        4. Authenticate to Microsoft tenant
           {manifest.DirectoryTenantId:D} using an administrator able
           to create Azure role assignments on the subscriptions that
           will be authorized.

        5. Explicitly select the subscriptions that Arty may inventory.

        This package never creates another App Registration,
        Enterprise Application, client secret, or certificate.

        It resolves the credential-bearing runtime service principal
        from the existing ApplicationOAuth ClientId. That principal
        may legitimately differ from the source-provenance service
        principal above.

        Delete this short-lived package after onboarding completes.
        """;

    private static string BuildPowerShell() =>
        """
        #Requires -Version 5.1

        [CmdletBinding()]
        param(
            [switch]$InstallDependencies
        )

        Set-StrictMode -Version Latest
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'

        $root =
            Split-Path `
                -Parent `
                $MyInvocation.MyCommand.Path

        $manifestPath =
            Join-Path `
                $root `
                'arty-azure-enrollment.json'

        if (
            -not (
                Test-Path `
                    -LiteralPath $manifestPath `
                    -PathType Leaf
            )
        ) {
            throw 'arty-azure-enrollment.json is missing.'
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

        function Ensure-Module {
            param(
                [Parameter(Mandatory)]
                [string]$Name
            )

            $module =
                Get-Module `
                    -ListAvailable `
                    -Name $Name |
                Sort-Object Version -Descending |
                Select-Object -First 1

            if ($null -ne $module) {
                return
            }

            $install =
                $InstallDependencies.IsPresent

            if (-not $install) {
                $answer =
                    Read-Host `
                        "$Name is required. Install for CurrentUser from PowerShell Gallery? [Y/N]"

                $install =
                    $answer -match
                        '^(?i:y|yes)$'
            }

            if (-not $install) {
                throw "$Name is required."
            }

            Install-Module `
                $Name `
                -Scope CurrentUser `
                -Repository PSGallery `
                -Force `
                -AllowClobber
        }

        if (
            [int]$manifest.schemaVersion -ne
                1 -or
            [string]$manifest.connectorType -ne
                'MicrosoftAzure'
        ) {
            throw 'Unsupported Arty Azure enrollment package.'
        }

        $artyInstanceId =
            Require-Guid `
                $manifest.artyInstanceId `
                'ArtyInstanceId'

        $organizationId =
            Require-Guid `
                $manifest.targetOrganizationId `
                'TargetOrganizationId'

        $enrollmentId =
            Require-Guid `
                $manifest.enrollmentId `
                'EnrollmentId'

        $tenantId =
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

        $sourceServicePrincipalId =
            Require-Guid `
                $manifest.sourceServicePrincipalId `
                'SourceServicePrincipalId'

        $readerRoleDefinitionId =
            Require-Guid `
                $manifest.readerRoleDefinitionId `
                'ReaderRoleDefinitionId'

        $completionUri =
            Require-HttpsUri `
                $manifest.completionUri `
                'CompletionUri'

        [void](
            Require-HttpsUri `
                $manifest.armBaseUri `
                'ArmBaseUri'
        )

        $expires =
            [DateTimeOffset]::Parse(
                [string]$manifest.expiresAtUtc,
                [System.Globalization.CultureInfo]::InvariantCulture
            )

        if (
            $expires -le
                [DateTimeOffset]::UtcNow
        ) {
            throw 'This Azure onboarding package has expired.'
        }

        $actions =
            @(
                $manifest.requiredActions |
                ForEach-Object {
                    [string]$_
                } |
                Sort-Object
            )

        $expectedActions =
            @(
                'Microsoft.Authorization/roleAssignments/read'
                'Microsoft.Resources/subscriptions/resources/read'
            ) |
            Sort-Object

        if (
            [string]::Join(
                '|',
                $actions
            ) -cne
            [string]::Join(
                '|',
                $expectedActions
            )
        ) {
            throw 'Unexpected Azure action authority in package.'
        }

        Write-Output ''
        Write-Output 'Arty Microsoft Azure Onboarding'
        Write-Output '--------------------------------'
        Write-Output "Organization: $organizationId"
        Write-Output "Tenant: $tenantId"
        Write-Output "ApplicationOAuth Client: $clientId"
        Write-Output "Source provenance SP: $sourceServicePrincipalId"
        Write-Output "Azure role: Reader ($readerRoleDefinitionId)"
        Write-Output ''

        $confirmation =
            Read-Host `
                'Continue and authorize selected Azure subscriptions? [Y/N]'

        if (
            $confirmation -notmatch
                '^(?i:y|yes)$'
        ) {
            throw 'Azure onboarding was cancelled.'
        }

        Ensure-Module `
            'Az.Accounts'

        Ensure-Module `
            'Az.Resources'

        Import-Module `
            Az.Accounts `
            -ErrorAction Stop

        Import-Module `
            Az.Resources `
            -ErrorAction Stop

        $connected =
            $false

        try {
            Connect-AzAccount `
                -Tenant $tenantId `
                -Environment ([string]$manifest.azureEnvironment) `
                -Scope Process |
            Out-Null

            $connected =
                $true

            $context =
                Get-AzContext

            if ($null -eq $context) {
                throw 'Azure authentication did not return a context.'
            }

            $authenticatedTenant =
                Require-Guid `
                    $context.Tenant.Id `
                    'Authenticated tenant'

            if (
                $authenticatedTenant -ne
                    $tenantId
            ) {
                throw "Authenticated tenant '$authenticatedTenant' does not match '$tenantId'."
            }

            $principals =
                @(
                    Get-AzADServicePrincipal `
                        -ApplicationId $clientId
                )

            if ($principals.Count -ne 1) {
                throw "Expected exactly one runtime service principal for ClientId '$clientId'; found $($principals.Count)."
            }

            $runtimeServicePrincipalId =
                Require-Guid `
                    $principals[0].Id `
                    'Runtime ServicePrincipalId'

            $subscriptions =
                @(
                    Get-AzSubscription `
                        -TenantId $tenantId |
                    Where-Object {
                        [string]$_.State -eq
                            'Enabled'
                    } |
                    Sort-Object Name,Id
                )

            if ($subscriptions.Count -eq 0) {
                throw 'No enabled Azure subscriptions are visible to this administrator.'
            }

            Write-Output ''
            Write-Output 'Available subscriptions'
            Write-Output '-----------------------'

            for (
                $i = 0;
                $i -lt $subscriptions.Count;
                $i++
            ) {
                Write-Output (
                    '[' +
                    ($i + 1) +
                    '] ' +
                    $subscriptions[$i].Name +
                    ' | ' +
                    $subscriptions[$i].Id
                )
            }

            $selection =
                Read-Host `
                    'Enter comma-separated subscription numbers, or ALL'

            $selected =
                @()

            if (
                $selection -match
                    '^(?i:all)$'
            ) {
                $selected =
                    @(
                        $subscriptions
                    )
            }
            else {
                $indexes =
                    [System.Collections.Generic.HashSet[int]]::new()

                foreach (
                    $item in
                        @(
                            $selection -split ','
                        )
                ) {
                    $number =
                        0

                    if (
                        -not [int]::TryParse(
                            $item.Trim(),
                            [ref]$number
                        ) -or
                        $number -lt 1 -or
                        $number -gt
                            $subscriptions.Count
                    ) {
                        throw "Invalid subscription selection '$item'."
                    }

                    [void]$indexes.Add(
                        $number - 1
                    )
                }

                foreach (
                    $index in
                        @(
                            $indexes |
                            Sort-Object
                        )
                ) {
                    $selected +=
                        $subscriptions[$index]
                }
            }

            if ($selected.Count -eq 0) {
                throw 'At least one subscription must be selected.'
            }

            if (
                $selected.Count -gt
                    [int]$manifest.maximumSubscriptions
            ) {
                throw 'Selected subscription count exceeds the governed limit.'
            }

            $reader =
                Get-AzRoleDefinition `
                    -Id $readerRoleDefinitionId

            if (
                $null -eq $reader -or
                [string]$reader.Name -ne
                    'Reader'
            ) {
                throw 'Canonical Azure Reader role could not be resolved.'
            }

            foreach (
                $subscription in
                    $selected
            ) {
                $subscriptionId =
                    Require-Guid `
                        $subscription.Id `
                        'SubscriptionId'

                Set-AzContext `
                    -TenantId $tenantId `
                    -SubscriptionId $subscriptionId |
                Out-Null

                $scope =
                    '/subscriptions/' +
                    $subscriptionId.ToString('D')

                $existing =
                    @(
                        Get-AzRoleAssignment `
                            -ObjectId $runtimeServicePrincipalId `
                            -Scope $scope `
                            -ErrorAction SilentlyContinue |
                        Where-Object {
                            [string]$_.Scope -eq
                                $scope -and
                            [string]$_.RoleDefinitionId -eq
                                $readerRoleDefinitionId.ToString('D')
                        }
                    )

                if ($existing.Count -gt 1) {
                    throw "Multiple direct Reader assignments were detected at '$scope'."
                }

                if ($existing.Count -eq 0) {
                    New-AzRoleAssignment `
                        -ObjectId $runtimeServicePrincipalId `
                        -RoleDefinitionId $readerRoleDefinitionId `
                        -Scope $scope |
                    Out-Null
                }

                $verified =
                    @(
                        Get-AzRoleAssignment `
                            -ObjectId $runtimeServicePrincipalId `
                            -Scope $scope `
                            -ErrorAction Stop |
                        Where-Object {
                            [string]$_.Scope -eq
                                $scope -and
                            [string]$_.RoleDefinitionId -eq
                                $readerRoleDefinitionId.ToString('D')
                        }
                    )

                if ($verified.Count -ne 1) {
                    throw "Direct Reader assignment could not be verified at '$scope'."
                }

                Write-Output (
                    'Reader verified: ' +
                    $subscription.Name +
                    ' | ' +
                    $subscriptionId
                )
            }

            $subscriptionIds =
                @(
                    $selected |
                    ForEach-Object {
                        (
                            Require-Guid `
                                $_.Id `
                                'SubscriptionId'
                        ).ToString('D')
                    }
                )

            $body =
                @{
                    enrollmentToken =
                        [string]$manifest.enrollmentToken

                    artyInstanceId =
                        $artyInstanceId.ToString('D')

                    directoryTenantId =
                        $tenantId.ToString('D')

                    clientId =
                        $clientId.ToString('D')

                    enterpriseApplicationId =
                        $enterpriseApplicationId.ToString('D')

                    servicePrincipalId =
                        $runtimeServicePrincipalId.ToString('D')

                    observedReaderRoleDefinitionId =
                        $readerRoleDefinitionId.ToString('D')

                    selectedSubscriptionIds =
                        $subscriptionIds

                    cloudEnvironment =
                        [string]$manifest.cloudEnvironment

                    packageFingerprint =
                        [string]$manifest.packageFingerprint

                    expiresAtUtc =
                        $expires.UtcDateTime.ToString('O')

                    packageSignature =
                        [string]$manifest.packageSignature

                    grantedActions =
                        @(
                            'Microsoft.Resources/subscriptions/resources/read'
                            'Microsoft.Authorization/roleAssignments/read'
                        )
                } |
                ConvertTo-Json `
                    -Depth 8

            $completion =
                Invoke-RestMethod `
                    -Method POST `
                    -Uri $completionUri.AbsoluteUri `
                    -ContentType 'application/json' `
                    -Body $body `
                    -TimeoutSec 60

            if (
                [string]$completion.status -ne
                    'Submitted'
            ) {
                throw "Unexpected Arty status '$($completion.status)'."
            }

            Write-Output ''
            Write-Output 'Azure Reader provisioning completed.'
            Write-Output "Runtime service principal: $runtimeServicePrincipalId"
            Write-Output "Subscriptions: $($subscriptionIds.Count)"
            Write-Output "Enrollment submitted: $enrollmentId"
            Write-Output ''
            Write-Output 'Return to Arty and select Validate & activate.'
        }
        finally {
            if ($connected) {
                Disconnect-AzAccount `
                    -Scope Process `
                    -ErrorAction SilentlyContinue |
                Out-Null
            }
        }
        """;
}