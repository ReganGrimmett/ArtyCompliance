export type ArtifactWorkspaceDetail = {

  id:string

  name:string

  status:string

  owner:string

  artifactType?:string

  lifecycleState?:string

  version?:string

  applicability?:string

  frameworkMappings:string[]

  evidenceCount:number

  concurrencyToken?:string

}


export function mapArtifactWorkspaceDetail(
  object:any,
):ArtifactWorkspaceDetail | undefined {

  if (!object) {
    return undefined
  }


  return {

    id: object.id,

    name: object.name,

    status: object.status,

    owner:
      object.metadata?.owner ??
      "Unknown",

    artifactType:
      object.metadata?.artifactType,

    lifecycleState:
      object.metadata?.lifecycleState,

    version:
      object.metadata?.version,

    applicability:
      object.metadata?.applicability,

    frameworkMappings:
      object.metadata?.frameworkMappings
        ? String(
            object.metadata.frameworkMappings,
          )
          .split(",")
        : [],

    evidenceCount:
      Number(
        object.metadata?.evidenceCount ??
        0,
      ),

    concurrencyToken:
      object.metadata?.concurrencyToken ??
      object.concurrencyToken ??
      undefined,

  }

}

