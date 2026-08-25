import {
assessmentWorkspacePermissions,
} from "../models/assessmentExperienceModel"


export function canViewAssessmentSection(

section:string,

permissions:string[]

){

const rule =
assessmentWorkspacePermissions.find(
item =>
item.section === section
)


if(!rule){

return false

}


return permissions.includes(
rule.permission
)

}
