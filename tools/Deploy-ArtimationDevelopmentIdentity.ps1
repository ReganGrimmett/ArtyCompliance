param(
    [Parameter(Mandatory)][Guid]$TargetOrganizationId,
    [Parameter(Mandatory)][Guid]$DirectoryTenantId,
    [Parameter(Mandatory)][ValidateSet('Web','Windows')][string]$RunnerType,
    [Parameter()][ValidateRange(1,10)][int]$RunnerSlot=1,
    [Parameter(Mandatory)][string]$StateDirectory
)
# Fixed governed deployment operation, never a remote shell or arbitrary customer Script.
$ErrorActionPreference='Stop'
$utf8=[Text.UTF8Encoding]::new($false)
function Graph([string]$method,[string]$path,$body=$null){
    $argv=@('rest','--method',$method,'--url',('https://graph.microsoft.com/v1.0/'+$path),'--only-show-errors','--output','json')
    $temporary=$null
    try {
        if($null -ne $body){
            $temporary=Join-Path $StateDirectory ('graph-'+[Guid]::NewGuid().ToString('N')+'.json')
            [IO.File]::WriteAllText($temporary,($body|ConvertTo-Json -Depth 20 -Compress),$utf8)
            $argv+=@('--body',('@'+$temporary),'--headers','Content-Type=application/json')
        }
        $result=& az @argv 2>$null
        if($LASTEXITCODE -ne 0){throw 'artimation.deployment.graph_operation_denied'}
        if($result){return (($result -join [Environment]::NewLine)|ConvertFrom-Json)}
    }finally{if($temporary -and (Test-Path -LiteralPath $temporary)){Remove-Item -LiteralPath $temporary -Force}}
}
function Save-State($value){
    $temporary=$statePath+'.pending'
    [IO.File]::WriteAllText($temporary,($value|ConvertTo-Json -Depth 20),$utf8)
    [IO.File]::Move($temporary,$statePath,$true)
}
try {
    if(-not $IsWindows -or $TargetOrganizationId -eq [Guid]::Empty -or $DirectoryTenantId -eq [Guid]::Empty){throw 'artimation.deployment.profile_unsupported'}
    if(-not [IO.Path]::IsPathFullyQualified($StateDirectory) -or -not(Test-Path -LiteralPath $StateDirectory -PathType Container)){throw 'artimation.deployment.state_unavailable'}
    $actualTenant=(& az account show --query tenantId --output tsv --only-show-errors 2>$null)
    if($LASTEXITCODE -ne 0 -or [string]$actualTenant -ne $DirectoryTenantId.ToString('D')){throw 'artimation.deployment.operator_tenant_mismatch'}
    $statePath=Join-Path $StateDirectory 'identity.json'
    $deploymentState=if(Test-Path -LiteralPath $statePath){Get-Content -LiteralPath $statePath -Raw|ConvertFrom-Json}else{
        [pscustomobject]@{SchemaVersion=1;TargetOrganizationId=$TargetOrganizationId;DirectoryTenantId=$DirectoryTenantId;RunnerType=$RunnerType;RunnerSlot=$RunnerSlot;RunnerInstanceId=[Guid]::NewGuid();ResourceApplicationId=$null;ResourceServicePrincipalId=$null;RunnerApplicationId=$null;RunnerServicePrincipalId=$null;CertificateThumbprint=$null;CertificateSha256=$null;RoleId=$null}
    }
    if($deploymentState.PSObject.Properties.Name -notcontains 'RunnerSlot'){$deploymentState|Add-Member -NotePropertyName RunnerSlot -NotePropertyValue 1}
    if($deploymentState.TargetOrganizationId -ne $TargetOrganizationId -or $deploymentState.DirectoryTenantId -ne $DirectoryTenantId -or $deploymentState.RunnerType -ne $RunnerType -or [int]$deploymentState.RunnerSlot -ne $RunnerSlot){throw 'artimation.deployment.identity_state_mismatch'}
    Save-State $deploymentState
    if(-not $deploymentState.CertificateThumbprint){
        $slotName=if($RunnerSlot -eq 1){''}else{' Standby '+$RunnerSlot}
        $subject='CN=ARTY Artimation '+$RunnerType+$slotName+' '+$TargetOrganizationId.ToString('N')
        $existingCertificates=@(Get-ChildItem Cert:\CurrentUser\My|Where-Object {$_.Subject -eq $subject -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date).AddMinutes(5)})
        if($existingCertificates.Count -gt 1){throw 'artimation.deployment.certificate_ambiguous'}
        $certificate=if($existingCertificates.Count -eq 1){$existingCertificates[0]}else{New-SelfSignedCertificate -Type Custom -Subject $subject -CertStoreLocation Cert:\CurrentUser\My -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyExportPolicy NonExportable -KeyUsage DigitalSignature -NotAfter (Get-Date).AddMonths(6)}
        $deploymentState.CertificateThumbprint=$certificate.Thumbprint
        $deploymentState.CertificateSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($certificate.RawData)).ToLowerInvariant()
        Save-State $deploymentState
    }
    $certificate=Get-Item -LiteralPath ('Cert:\CurrentUser\My\'+$deploymentState.CertificateThumbprint)
    if(-not $certificate.HasPrivateKey -or $certificate.NotAfter -le (Get-Date).AddMinutes(5) -or [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($certificate.RawData)).ToLowerInvariant() -ne $deploymentState.CertificateSha256){throw 'artimation.deployment.certificate_unavailable'}
    # Separate workload API resource; never mutate ARTY human-authentication applications.
    $resourceName='ARTY Artimation Development Workload API'
    $apps=Graph GET ('applications?'+[Uri]::EscapeDataString('$filter')+'='+[Uri]::EscapeDataString("displayName eq '$resourceName'"))
    if(@($apps.value).Count -gt 1){throw 'artimation.deployment.resource_ambiguous'}
    if(@($apps.value).Count -eq 0){
        $role=[Guid]::NewGuid()
        $resource=Graph POST 'applications' @{displayName=$resourceName;signInAudience='AzureADMyOrg';tags=@('ARTY.Artimation.WorkloadApi.Development');api=@{requestedAccessTokenVersion=2};optionalClaims=@{accessToken=@(@{name='idtyp';source=$null;essential=$false;additionalProperties=@()})};appRoles=@(@{id=$role.ToString('D');allowedMemberTypes=@('Application');displayName='Artimation Runner';description='Authenticated governed ARTY Artimation runner workload';isEnabled=$true;value='Artimation.Runner'})}
        $deploymentState.ResourceApplicationId=$resource.appId; Save-State $deploymentState
    }else{$resource=$apps.value[0]}
    if($resource.tags -notcontains 'ARTY.Artimation.WorkloadApi.Development' -or $resource.signInAudience -ne 'AzureADMyOrg' -or $deploymentState.ResourceApplicationId -and $resource.appId -ne $deploymentState.ResourceApplicationId){throw 'artimation.deployment.resource_not_approved'}
    # Resource-owned optional claim required by ARTY's app-only principal validator.
    # Preserve every other optional claim; never change a human or collector resource.
    $resourceClaims=Graph GET ('applications/'+$resource.id+'?'+[Uri]::EscapeDataString('$select')+'=id,optionalClaims')
    $accessClaims=@($resourceClaims.optionalClaims.accessToken|Where-Object{$null -ne $_})
    $applicationType=@($accessClaims|Where-Object{$_.name -eq 'idtyp'})
    if($applicationType.Count -gt 1 -or $applicationType.Count -eq 1 -and (@($applicationType[0].additionalProperties).Count -gt 0 -or $applicationType[0].source)) {throw 'artimation.deployment.resource_not_approved'}
    if($applicationType.Count -eq 0){
        Graph PATCH ('applications/'+$resource.id) @{optionalClaims=@{
            accessToken=@($accessClaims)+@(@{name='idtyp';source=$null;essential=$false;additionalProperties=@()})
            idToken=@($resourceClaims.optionalClaims.idToken|Where-Object{$null -ne $_})
            saml2Token=@($resourceClaims.optionalClaims.saml2Token|Where-Object{$null -ne $_})
        }}|Out-Null
    }
    $expectedUri='api://'+$resource.appId
    if(@($resource.identifierUris).Count -eq 0){Graph PATCH ('applications/'+$resource.id) @{identifierUris=@($expectedUri)}|Out-Null}
    elseif(@($resource.identifierUris).Count -ne 1 -or $resource.identifierUris[0] -ne $expectedUri){throw 'artimation.deployment.resource_not_approved'}
    $roles=@($resource.appRoles|Where-Object{$_.value -eq 'Artimation.Runner' -and $_.isEnabled -and $_.allowedMemberTypes -contains 'Application'})
    if($roles.Count -ne 1 -or $resource.api.requestedAccessTokenVersion -ne 2){throw 'artimation.deployment.resource_not_approved'}
    $resourceSp=Graph GET ('servicePrincipals?'+[Uri]::EscapeDataString('$filter')+'='+[Uri]::EscapeDataString("appId eq '$($resource.appId)'"))
    if(@($resourceSp.value).Count -gt 1){throw 'artimation.deployment.resource_ambiguous'}
    $resourcePrincipal=if(@($resourceSp.value).Count -eq 0){Graph POST 'servicePrincipals' @{appId=$resource.appId}}else{$resourceSp.value[0]}
    $deploymentState.ResourceApplicationId=$resource.appId; $deploymentState.ResourceServicePrincipalId=$resourcePrincipal.id; $deploymentState.RoleId=$roles[0].id
    Save-State $deploymentState
    $slotName=if($RunnerSlot -eq 1){''}else{' Standby '+$RunnerSlot}
    $name='ARTY Artimation '+$RunnerType+$slotName+' '+$TargetOrganizationId.ToString('N')
    $apps=Graph GET ('applications?'+[Uri]::EscapeDataString('$filter')+'='+[Uri]::EscapeDataString("displayName eq '$name'"))
    if(@($apps.value).Count -gt 1){throw 'artimation.deployment.runner_identity_ambiguous'}
    if(@($apps.value).Count -eq 0){
        $application=Graph POST 'applications' @{displayName=$name;signInAudience='AzureADMyOrg';tags=@('ARTY.Artimation.Development',$TargetOrganizationId.ToString('D'),('ARTY.Artimation.RunnerSlot.'+$RunnerSlot));keyCredentials=@(@{type='AsymmetricX509Cert';usage='Verify';key=[Convert]::ToBase64String($certificate.RawData);displayName='ARTY governed runner certificate';startDateTime=$certificate.NotBefore.ToUniversalTime().ToString('o');endDateTime=$certificate.NotAfter.ToUniversalTime().ToString('o')})}
    }else{
        $application=$apps.value[0]
        if($application.tags -notcontains 'ARTY.Artimation.Development' -or $application.tags -notcontains $TargetOrganizationId.ToString('D') -or ($RunnerSlot -gt 1 -and $application.tags -notcontains ('ARTY.Artimation.RunnerSlot.'+$RunnerSlot)) -or $deploymentState.RunnerApplicationId -and $application.appId -ne $deploymentState.RunnerApplicationId){throw 'artimation.deployment.runner_identity_mismatch'}
        $exact=Graph GET ('applications/'+$application.id+'?'+[Uri]::EscapeDataString('$select')+'=id,appId,keyCredentials')
        if(@($exact.keyCredentials|Where-Object{$_.key -eq [Convert]::ToBase64String($certificate.RawData)}).Count -ne 1){throw 'artimation.deployment.certificate_registration_mismatch'}
    }
    $principals=Graph GET ('servicePrincipals?'+[Uri]::EscapeDataString('$filter')+'='+[Uri]::EscapeDataString("appId eq '$($application.appId)'"))
    if(@($principals.value).Count -gt 1){throw 'artimation.deployment.runner_identity_ambiguous'}
    $principal=if(@($principals.value).Count -eq 0){Graph POST 'servicePrincipals' @{appId=$application.appId}}else{$principals.value[0]}
    $assignments=Graph GET ('servicePrincipals/'+$principal.id+'/appRoleAssignments')
    $exact=@($assignments.value|Where-Object{$_.resourceId -eq $resourcePrincipal.id -and $_.appRoleId -eq $roles[0].id})
    if($exact.Count -gt 1){throw 'artimation.deployment.runner_role_ambiguous'}
    if($exact.Count -eq 0){Graph POST ('servicePrincipals/'+$principal.id+'/appRoleAssignments') @{principalId=$principal.id;resourceId=$resourcePrincipal.id;appRoleId=$roles[0].id}|Out-Null}
    $deploymentState.RunnerApplicationId=$application.appId; $deploymentState.RunnerServicePrincipalId=$principal.id; Save-State $deploymentState
    $deploymentState|ConvertTo-Json -Depth 20 -Compress
}catch{
    $safe=[string]$_.Exception.Message
    if($safe -notmatch '^artimation\.deployment\.[a-z_]+$'){$safe='artimation.deployment.provisioning_failed'}
    [Console]::Error.WriteLine($safe)
    exit 1
}
