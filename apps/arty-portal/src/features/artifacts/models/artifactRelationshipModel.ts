export type ArtifactRelationship = {

  id:string

  artifactId:string

  name:string

  details:string

  type:string

  relationshipType?:string

  framework?:string

  controlId?:string

  objectiveId?:string

  assessmentId?:string

  status:string

}


export const artifactRelationshipPreview:
ArtifactRelationship[] = [

  {
    id:
      "relationship-1",

    artifactId:
      "artifact-1",

    name:
      "CMMC Assessment A",

    details:
      "Linked assessment relationship.",

    type:
      "Framework",

    relationshipType:
      "Framework Mapping",

    framework:
      "CMMC",

    controlId:
      "AC.L2-3.1.1",

    objectiveId:
      "AC.L2-3.1.1[a]",

    status:
      "Active",

  },

]


export function hasArtifactRelationships(
relationships:ArtifactRelationship[],
):boolean {

return relationships.length > 0

}

