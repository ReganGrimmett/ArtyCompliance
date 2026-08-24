export type DocumentLifecycleState =
 | "Draft"
 | "Review"
 | "Approved"
 | "Published"
 | "Archived"


export function canTransitionDocument(
 from:DocumentLifecycleState,
 to:DocumentLifecycleState,
){

 if(
  from==="Draft" &&
  to==="Review"
 ){
  return true
 }

 if(
  from==="Review" &&
  to==="Approved"
 ){
  return true
 }

 if(
  from==="Approved" &&
  to==="Published"
 ){
  return true
 }

 return false

}
