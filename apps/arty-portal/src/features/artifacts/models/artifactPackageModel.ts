export interface EvidencePackageState {

 id:string

 name:string

 artifactIds:string[]

 assessmentId:string

 status:string

}


export function packageContainsArtifact(
 pkg:EvidencePackageState,
 artifactId:string,
){

 return pkg.artifactIds.includes(
  artifactId,
 )

}
