import {
describe,
expect,
test
} from "vitest"

import {
canTransitionFinding
} from "./findingLifecycleModel"

import {
calculateRiskScore
} from "./riskAssessmentModel"


describe(
"Finding lifecycle engine",
()=>{

test(
"allows remediation transition",
()=>{

expect(
canTransitionFinding(
"Accepted",
"Remediation"
)
)
.toBe(true)

}

)


test(
"calculates finding risk",
()=>{

expect(
calculateRiskScore({

findingId:"f1",

likelihood:4,

impact:5,

level:"High"

})
)
.toBe(20)

}

)

}
)
