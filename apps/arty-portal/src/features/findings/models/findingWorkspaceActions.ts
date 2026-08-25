export type FindingLifecycleStatus =
    | "Open"
    | "InRemediation"
    | "AcceptedRisk"
    | "Resolved"
    | "Closed"



export function availableFindingActions(
    status: FindingLifecycleStatus,
){

switch(status){

case "Open":
return [
    "Start Remediation",
    "Accept Risk",
]

case "InRemediation":
return [
    "Mark Resolved",
    "Accept Risk",
]

case "Resolved":
return [
    "Close Finding",
]

case "AcceptedRisk":
return [
    "Close Finding",
]

default:
return []

}

}
