export interface EvidenceCollection {
fileName:string
artifactId:string
requirementId:string
owner:string
}

export function isAssociated(
collection:EvidenceCollection
){
return Boolean(
collection.artifactId &&
collection.requirementId
)
}
