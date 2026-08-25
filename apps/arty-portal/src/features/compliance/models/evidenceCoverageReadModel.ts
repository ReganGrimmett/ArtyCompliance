export interface EvidenceCoverageSummary {

totalRequired:number

validated:number

missing:number

expired:number

}


export function evidenceCoveragePercentage(
summary:EvidenceCoverageSummary
){

if(summary.totalRequired===0){

return 100

}

return Math.round(
(summary.validated /
summary.totalRequired)
*100
)

}
