import {
describe,
expect,
test
} from "vitest"

import {
isFindingOperationallyReady
} from "./findingCompletionReadinessModel"

import {
validateFindingTenant
} from "./findingTenantBoundaryModel"


describe(
"Finding and POA&M completion validation",
()=>{

test(
"confirms finding readiness",
()=>{

expect(
isFindingOperationallyReady({

lifecycleComplete:true,

riskComplete:true,

ownershipComplete:true,

remediationComplete:true,

evidenceComplete:true,

tenantIsolationComplete:true

})
)
.toBe(true)

}

)


test(
"enforces tenant isolation",
()=>{

expect(
validateFindingTenant({

findingTenantId:"tenant1",

requestTenantId:"tenant1"

})
)
.toBe(true)

}

)

}
)
