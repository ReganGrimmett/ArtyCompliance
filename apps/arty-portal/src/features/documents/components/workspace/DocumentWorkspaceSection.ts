export type DocumentWorkspaceSection =
  | "overview"
  | "editor"
  | "compliance"
  | "relationships"
  | "versions"
  | "activity"
  | "approvals"


export const documentWorkspaceSections = [
  {
    id:"overview",
    label:"Overview",
  },
  {
    id:"editor",
    label:"Edit",
  },
  {
    id:"compliance",
    label:"Compliance",
  },
  {
    id:"relationships",
    label:"Relationships",
  },
  {
    id:"versions",
    label:"Versions",
  },
  {
    id:"activity",
    label:"Activity",
  },
  {
    id:"approvals",
    label:"Approvals",
  },
] as const
