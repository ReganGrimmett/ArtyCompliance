export interface SSPPublishingContext {

reviewComplete:boolean

approved:boolean

versionCreated:boolean

}


export function canPublishSSP(
context:SSPPublishingContext
){

return (
context.reviewComplete &&
context.approved &&
context.versionCreated
)

}
