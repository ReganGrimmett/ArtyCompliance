export interface DocumentPublishingContext {

reviewComplete:boolean

approved:boolean

}


export function canPublishDocument(
context:DocumentPublishingContext
){

return (
context.reviewComplete &&
context.approved
)

}
