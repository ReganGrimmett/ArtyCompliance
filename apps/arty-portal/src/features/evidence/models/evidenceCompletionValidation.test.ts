import {
describe,
expect,
test
} from "vitest"

import {
isEvidenceOperationallyReady
} from "./evidenceCompletionReadinessModel"

import {
validateEvidenceTenant
} from "./evidenceTenantValidationModel"


describe(
"Evidence completion validation",
()=>{


test(
"confirms evidence operational readiness",
()=>{

expect(
isEvidenceOperationallyReady({

lifecycleComplete:true,

validationComplete:true,

historyComplete:true,

assessmentIntegrationComplete:true,

ownershipComplete:true,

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
validateEvidenceTenant({

evidenceTenantId:"tenant1",

requestTenantId:"tenant1"

})
)
.toBe(true)

}

)

}
)
