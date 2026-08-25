export interface DocumentGovernanceContext {

actorId:string

permissions:string[]

}


export function canGovernDocument(
context:DocumentGovernanceContext,
action:string
){

const requiredPermissions:Record<string,string> = {

SubmitReview:"Review",

ApproveDocument:"Approve",

PublishDocument:"Publish",

ArchiveDocument:"Archive"

}


return context.permissions.includes(
requiredPermissions[action]
)

}
