import {
describe,
expect,
test
} from "vitest"

import {
canTransitionPOAM
} from "./poamLifecycleModel"

import {
requiresAttention
} from "./poamRiskVisibilityModel"


describe(
"POA&M operational workflow",
()=>{

test(
"allows activation",
()=>{

expect(
canTransitionPOAM(
"Draft",
"Active"
)
)
.toBe(true)

}

)


test(
"detects high risk items",
()=>{

expect(
requiresAttention({

poamId:"p1",

riskLevel:"High",

overdue:false

})
)
.toBe(true)

}

)

}
)
