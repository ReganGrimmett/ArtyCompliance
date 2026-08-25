export interface ArtifactLibraryItem {

id:string

name:string

ownership:string

version:string

classification:string

}


export const artifactLibraryPreview:

ArtifactLibraryItem[]=[

{
id:"artifact-001",
name:"CMMC Evidence Collection Template",
ownership:"Provider",
version:"v2",
classification:"Reusable Provider Asset",
},

{
id:"artifact-002",
name:"Organization Evidence Package",
ownership:"Organization",
version:"v1",
classification:"Tenant Content",
},

]
