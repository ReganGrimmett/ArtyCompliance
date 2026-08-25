export interface ComplianceHealthSummary {

requirements:number

coveredRequirements:number

validatedEvidence:number

openFindings:number

}


export function complianceHealthScore(
summary:ComplianceHealthSummary
){

if(summary.requirements===0){

return 100

}

const coverage =
summary.coveredRequirements /
summary.requirements

const evidence =
summary.validatedEvidence /
summary.requirements

const findingPenalty =
summary.openFindings * 2


return Math.max(
0,
Math.round(
(
coverage * 50
+
evidence * 50
)
-
findingPenalty
)
)

}
