import {
describe,
expect,
it,
} from "vitest"


import {
findingRiskLabel,
} from "./findingWorkspaceModel"



describe(
"finding workspace model",
()=>{


it(
"identifies critical risk",
()=>{

expect(
findingRiskLabel(
{
totalFindings:5,
openFindings:5,
criticalFindings:1,
highRiskFindings:0,
overdueRemediations:0,
acceptedRiskItems:0,
},
)
)
.toContain(
"Critical"
)

})


}
)
