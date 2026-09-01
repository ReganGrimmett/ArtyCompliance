export type AccountCapabilityMode =
  | "provider"
  | "organization"

export type AccountCapabilitySource =
  | "identity"
  | "developerOverride"


export type AccountCapabilities = {

  canManageOrganizations: boolean

  canManageServiceAgreements: boolean

  canAccessProviderOperations: boolean

  canManageFrameworks: boolean

  canManageAssessments: boolean

  canManageArtifacts: boolean

  canManageDocuments: boolean

  canManageTasks: boolean

  canManageFindings: boolean

  canViewReports: boolean

  canManageAutomation: boolean

  canManageAdmin: boolean

}


export function capabilitiesForAccountMode(
  mode: AccountCapabilityMode,
  source: AccountCapabilitySource = "identity",
): AccountCapabilities {

  void source

  return capabilitiesForResolvedAccountMode(mode)
}

function capabilitiesForResolvedAccountMode(
  mode: AccountCapabilityMode,
): AccountCapabilities {


  if(mode === "provider"){

    return {

      canManageOrganizations:true,

      canManageServiceAgreements:true,

      canAccessProviderOperations:true,

      canManageFrameworks:true,

      canManageAssessments:true,

      canManageArtifacts:true,

      canManageDocuments:true,

      canManageTasks:true,

      canManageFindings:true,

      canViewReports:true,

      canManageAutomation:true,

      canManageAdmin:true,

    }

  }


  return {

    canManageOrganizations:false,

    canManageServiceAgreements:false,

    canAccessProviderOperations:false,

    canManageFrameworks:true,

    canManageAssessments:true,

    canManageArtifacts:true,

    canManageDocuments:true,

    canManageTasks:true,

    canManageFindings:true,

    canViewReports:true,

    canManageAutomation:true,

    canManageAdmin:false,

  }

}


