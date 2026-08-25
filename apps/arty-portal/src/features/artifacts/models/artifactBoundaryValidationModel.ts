export interface ArtifactBoundaryContext {

artifactProviderOwned:boolean

contentOwner:string

targetStorage:string

}


export function violatesProviderBoundary(
context:ArtifactBoundaryContext
){

return (
context.artifactProviderOwned &&
context.contentOwner==="Provider" &&
context.targetStorage==="Organization"
)

}
