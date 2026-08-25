export type EnterpriseWorkspaceRoute =
 | "documents"
 | "artifacts"
 | "evidence"
 | "ssp"
 | "findings"
 | "poam"
 | "frameworks"


export function isEnterpriseWorkspaceRoute(
 value:string
){

 return [
  "documents",
  "artifacts",
  "evidence",
  "ssp",
  "findings",
  "poam",
  "frameworks"
 ].includes(value)

}
