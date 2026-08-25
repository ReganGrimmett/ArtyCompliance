export interface FindingWorkspaceState {

 id:string

 title:string

 severity:
  | "Low"
  | "Medium"
  | "High"
  | "Critical"

 status:string

 owner?:string

}


export function isCriticalFinding(
 finding:FindingWorkspaceState,
){

 return finding.severity === "Critical"

}
