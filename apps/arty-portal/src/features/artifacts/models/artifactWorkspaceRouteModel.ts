export type ArtifactWorkspaceTab =
  | "overview"
  | "assessments-using"
  | "details"
  | "versions"


export const artifactWorkspaceTabs:
readonly ArtifactWorkspaceTab[] = [
  "overview",
  "assessments-using",
  "details",
  "versions",
]


export function buildArtifactWorkspaceRoute(
  artifactId:string,
  tab:ArtifactWorkspaceTab = "overview",
){

  const base =
    `/artifacts/${encodeURIComponent(
      artifactId,
    )}`

  return tab === "overview"
    ? base
    : `${base}?tab=${tab}`

}


export function resolveArtifactWorkspaceTab(
  value:string | null | undefined,
):ArtifactWorkspaceTab {

  return artifactWorkspaceTabs.includes(
    value as ArtifactWorkspaceTab,
  )
    ? value as ArtifactWorkspaceTab
    : "overview"

}