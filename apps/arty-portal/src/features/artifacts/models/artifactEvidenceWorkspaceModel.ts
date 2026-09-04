export type ArtifactEvidenceStatus =
  | "Requested"
  | "Uploaded"
  | "Under Review"
  | "Accepted"
  | "Rejected"


export type ArtifactEvidenceItem = {

  id:string

  artifactDefinitionId:string

  name:string

  status:ArtifactEvidenceStatus

  source:string

  uploadedBy:string

  uploadedAtUtc:string

  notes?:string

}


export function createLocalEvidenceItem(
  input:{
    artifactDefinitionId:string
    name:string
  }
):ArtifactEvidenceItem {

  return {

    id:
      crypto.randomUUID(),

    artifactDefinitionId:
      input.artifactDefinitionId,

    name:
      input.name,

    status:
      "Uploaded",

    source:
      "Artifact Workspace Upload",

    uploadedBy:
      "Current User",

    uploadedAtUtc:
      new Date().toISOString(),

  }

}


export const evidencePackagePreview = {

  required:
    0,

  collected:
    0,

  validated:
    0,

  missing:
    0,

  state:
    "Requested",

}

