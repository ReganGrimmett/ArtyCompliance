import type {
  WorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


type ArtifactWorkspaceDetailSource =
  WorkspaceObject & {
    concurrencyToken?:string
  }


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
  object:
    ArtifactWorkspaceDetailSource |
    null |
    undefined,
):ArtifactWorkspaceDetail | undefined {

  if(!object){
    return undefined
  }


  const metadata =
    object.metadata


  return {

    id:
      object.id,

    name:
      object.name,

    status:
      object.status,

    owner:
      metadata?.owner ??
      "Unknown",

    artifactType:
      metadata?.artifactType,

    lifecycleState:
      metadata?.lifecycleState,

    version:
      metadata?.version,

    applicability:
      metadata?.applicability,

    frameworkMappings:
      metadata?.frameworkMappings
        ? metadata.frameworkMappings
            .split(",")
            .map(
              value =>
                value.trim(),
            )
            .filter(
              value =>
                value.length > 0,
            )
        : [],

    evidenceCount:
      Number(
        metadata?.evidenceCount ??
        0,
      ),

    concurrencyToken:
      metadata?.concurrencyToken ||
      object.concurrencyToken ||
      undefined,

  }

}
