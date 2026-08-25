import {
describe,
expect,
test,
} from "vitest"

import {
calculateRiskScore,
} from "./findingRiskModel"


describe(
"finding remediation workflow",
()=>{

test(
"calculates finding risk",
()=>{

expect(
calculateRiskScore({
likelihood:4,
impact:5,
severity:"High"
})
)
.toBe(20)

}

)

}
)
