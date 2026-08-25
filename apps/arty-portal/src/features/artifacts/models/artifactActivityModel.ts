export interface ArtifactActivity {

 id:string

 action:string

 actor:string

 timestamp:string

}


export function createArtifactActivity(
 value:ArtifactActivity,
){

 return value

}
