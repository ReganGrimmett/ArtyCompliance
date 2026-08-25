import {
describe,
expect,
test,
} from "vitest"

import {
calculateRisk,
} from "./findingRiskVisualizationModel"


describe(
"finding risk visualization",
()=>{

test(
"calculates risk",
()=>{

expect(
calculateRisk({
likelihood:4,
impact:5
})
)
.toBe(20)

}

)

}

)
