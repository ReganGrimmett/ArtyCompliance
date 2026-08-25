export interface ArtifactOwnershipPolicy {

providerOwned:boolean

organizationStorageAllowed:boolean

exportAllowed:boolean

}


export function canStoreArtifactInOrganizationRepository(
policy:ArtifactOwnershipPolicy
){

return (
!policy.providerOwned &&
policy.organizationStorageAllowed
)

}


export function canExportArtifactDefinition(
policy:ArtifactOwnershipPolicy
){

return (
!policy.providerOwned &&
policy.exportAllowed
)

}
