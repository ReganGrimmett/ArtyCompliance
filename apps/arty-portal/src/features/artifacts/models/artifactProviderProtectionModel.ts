export interface ArtifactProtection {

providerOwned:boolean

protectedContent:boolean

}


export function isProtectedArtifact(
artifact:ArtifactProtection
){

return (
artifact.providerOwned &&
artifact.protectedContent
)

}
