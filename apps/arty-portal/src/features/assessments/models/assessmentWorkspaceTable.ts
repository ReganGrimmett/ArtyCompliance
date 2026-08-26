export type AssessmentSavedView = {
  id:string
  name:string
  description:string
  status:string
}


export const assessmentSavedViews:
AssessmentSavedView[] =
[
  {
    id:"active",
    name:"Active Assessments",
    description:
      "Assessments currently in progress.",
    status:"Active",
  },
  {
    id:"attention",
    name:"Needs Attention",
    description:
      "Assessments requiring action.",
    status:"Needs Attention",
  },
]
