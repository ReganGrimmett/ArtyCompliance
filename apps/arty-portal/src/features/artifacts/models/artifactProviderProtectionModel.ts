export interface ArtifactOwnershipContext {

artifactId:string

providerOwned:boolean

organizationOwned:boolean

}


export function canExportArtifact(
context:ArtifactOwnershipContext
){

return !context.providerOwned

}


export function isProviderProtected(
context:ArtifactOwnershipContext
){

return context.providerOwned

}

export function isProtectedArtifact(
value:{
providerOwned:boolean,
protectedContent:boolean
}
){

return (
value.providerOwned &&
value.protectedContent
)

}
