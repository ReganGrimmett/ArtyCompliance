import {
describe,
expect,
test,
} from "vitest"

import {
calculateRiskScore,
} from "./findingRiskAssessmentModel"


describe(
"finding risk",
()=>{

test(
"calculates risk score",
()=>{

expect(
calculateRiskScore({
severity:4,
likelihood:5,
impact:5
})
)
.toBe(25)

}

)

}

)
