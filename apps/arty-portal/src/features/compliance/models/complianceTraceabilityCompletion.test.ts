import {
describe,
expect,
test
} from "vitest"

import {
isTraceabilityOperationallyReady
} from "./complianceTraceabilityReadinessModel"

import {
canReconstructComplianceState
} from "./complianceHistoricalReconstructionModel"


describe(
"Compliance traceability completion",
()=>{


test(
"confirms lifecycle graph readiness",
()=>{

expect(
isTraceabilityOperationallyReady({

frameworkConnected:true,

requirementsConnected:true,

artifactsConnected:true,

evidenceConnected:true,

documentsConnected:true,

assessmentsConnected:true,

findingsConnected:true,

poamConnected:true,

historicalTrackingComplete:true,

tenantIsolationComplete:true

})
)
.toBe(true)

}

)


test(
"supports historical reconstruction",
()=>{

expect(
canReconstructComplianceState({

snapshotId:"snap1",

objectCount:50,

relationshipCount:100,

immutable:true

})
)
.toBe(true)

}

)

}
)
