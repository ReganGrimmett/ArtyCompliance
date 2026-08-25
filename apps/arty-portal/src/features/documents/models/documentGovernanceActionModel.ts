export type DocumentGovernanceAction =
 | "Submit Review"
 | "Approve"
 | "Reject"
 | "Publish"
 | "Archive"


export function isApprovalAction(
 action:DocumentGovernanceAction
){

 return (
  action === "Approve" ||
  action === "Reject"
 )

}
