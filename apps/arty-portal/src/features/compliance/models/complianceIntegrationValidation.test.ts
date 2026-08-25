import {
describe,
expect,
test
} from "vitest"

import {
isComplianceIntegrationReady
} from "./complianceIntegrationReadinessModel"

import {
isOperationValid
} from "./complianceEndToEndValidationModel"


describe(
"Compliance integration validation",
()=>{


test(
"confirms integration readiness",
()=>{

expect(
isComplianceIntegrationReady({

workspaceQueriesComplete:true,

workspaceMutationsComplete:true,

authorizationComplete:true,

tenantIsolationComplete:true,

auditIntegrationComplete:true,

relationshipOperationsComplete:true,

errorHandlingComplete:true

})
)
.toBe(true)

}

)


test(
"validates complete operation flow",
()=>{

expect(
isOperationValid({

authenticated:true,

authorized:true,

tenantValid:true,

operationCompleted:true,

auditRecorded:true

})
)
.toBe(true)

}

)

}
)
