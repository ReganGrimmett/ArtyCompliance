export type ArtifactTypeSource =
  | "Arty"
  | "Organization"
  | "Provider"

export type ArtifactTypeDefinition = {
  id:string
  name:string
  source:ArtifactTypeSource
  active:boolean
}

export const defaultArtifactTypes:
ArtifactTypeDefinition[] = [
  {
    id:"policy",
    name:"Policy",
    source:"Arty",
    active:true,
  },
  {
    id:"procedure",
    name:"Procedure",
    source:"Arty",
    active:true,
  },
  {
    id:"configuration-export",
    name:"Configuration Export",
    source:"Arty",
    active:true,
  },
  {
    id:"screenshot",
    name:"Screenshot",
    source:"Arty",
    active:true,
  },
  {
    id:"report",
    name:"Report",
    source:"Arty",
    active:true,
  },
]
