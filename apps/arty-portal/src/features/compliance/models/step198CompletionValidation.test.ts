import {
describe,
expect,
test
} from "vitest"

import {
isStep198Complete
} from "./step198CompletionReadinessModel"

import {
isComplianceLifecycleComplete
} from "./step198LifecycleValidationModel"


describe(
"Step 198 final validation",
()=>{


test(
"confirms Step 198 completion",
()=>{

expect(
isStep198Complete({

documentsComplete:true,

artifactsComplete:true,

evidenceComplete:true,

sspComplete:true,

findingsComplete:true,

poamComplete:true,

frameworksComplete:true,

traceabilityComplete:true,

apiIntegrationComplete:true,

securityValidationComplete:true

})
)
.toBe(true)

}

)


test(
"confirms compliance lifecycle",
()=>{

expect(
isComplianceLifecycleComplete({

requirementsConnected:true,

documentationConnected:true,

evidenceConnected:true,

assessmentConnected:true,

findingConnected:true,

remediationConnected:true

})
)
.toBe(true)

}

)

}
)
