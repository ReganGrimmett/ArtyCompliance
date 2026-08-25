export type ObjectiveExecutionStatus =
  | "trending-met"
  | "needs-evidence"
  | "trending-not-met"
  | "met"
  | "not-met"
  | "not-applicable"

export interface AssessmentExecutionObjective {
  id:string
  domain:string
  requirementId:string
  objectiveId:string
  objectiveText:string
  status:ObjectiveExecutionStatus
  evidenceCount:number
  findingCount:number
  preliminaryPoints:number
  maxPoints:number
}

export const assessmentExecutionObjectives:
AssessmentExecutionObjective[] = [
  {
    id:"objective-001",
    domain:"Access Control",
    requirementId:"AC.L2-3.1.1",
    objectiveId:"a",
    objectiveText:"Authorized users are identified.",
    status:"trending-met",
    evidenceCount:3,
    findingCount:0,
    preliminaryPoints:5,
    maxPoints:5,
  },
  {
    id:"objective-002",
    domain:"Access Control",
    requirementId:"AC.L2-3.1.1",
    objectiveId:"b",
    objectiveText:"System access is limited to authorized users.",
    status:"needs-evidence",
    evidenceCount:1,
    findingCount:0,
    preliminaryPoints:0,
    maxPoints:5,
  },
  {
    id:"objective-003",
    domain:"Audit and Accountability",
    requirementId:"AU.L2-3.3.1",
    objectiveId:"a",
    objectiveText:"Audit records are created and retained.",
    status:"trending-not-met",
    evidenceCount:2,
    findingCount:1,
    preliminaryPoints:-3,
    maxPoints:5,
  },
]

export interface AssessmentExecutionScore {
  earned:number
  available:number
  percentage:number
}

export function calculateAssessmentExecutionScore(
objectives:AssessmentExecutionObjective[],
):AssessmentExecutionScore {

  const available=
    objectives.reduce(
      (total,objective)=>total+objective.maxPoints,
      0,
    )

  const earned=
    objectives.reduce(
      (total,objective)=>total+objective.preliminaryPoints,
      0,
    )

  return {
    earned,
    available,
    percentage:
      available===0
        ? 0
        : Math.round((earned/available)*100),
  }
}
