import {
describe,
expect,
test
} from "vitest"

import {
isDocumentOperationallyReady
} from "./documentCompletionReadinessModel"

import {
validateDocumentTenant
} from "./documentTenantValidationModel"

import {
isArchivedDocumentMutable
} from "./documentWorkflowEdgeCaseModel"


describe(
"Document completion validation",
()=>{


test(
"confirms operational readiness",
()=>{

expect(
isDocumentOperationallyReady({

lifecycleComplete:true,

governanceComplete:true,

auditComplete:true,

tenantIsolationComplete:true,

apiContractsComplete:true

})
)
.toBe(true)

}

)


test(
"enforces tenant boundaries",
()=>{

expect(
validateDocumentTenant({

documentTenantId:"tenant1",

requestTenantId:"tenant1"

})
)
.toBe(true)

}

)


test(
"prevents archived mutation",
()=>{

expect(
isArchivedDocumentMutable(
"Archived"
)
)
.toBe(false)

}

)

}
)
