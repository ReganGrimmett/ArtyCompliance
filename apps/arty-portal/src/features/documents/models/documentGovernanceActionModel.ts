export type DocumentGovernanceAction =
"SubmitReview"
|
"Approve"
|
"Reject"
|
"Publish"
|
"Archive"
|
"Restore"


export interface DocumentGovernanceEvent {

documentId:string

action:DocumentGovernanceAction

actorId:string

timestamp:string

reason?:string

}


export function requiresReason(
action:DocumentGovernanceAction
){

return (
action==="Reject" ||
action==="Archive"
)

}
