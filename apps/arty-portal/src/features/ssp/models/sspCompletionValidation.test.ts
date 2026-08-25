import {
describe,
expect,
test
} from "vitest"

import {
isSSPOperationallyReady
} from "./sspCompletionReadinessModel"

import {
isValidSSPSnapshot
} from "./sspVersionValidationModel"


describe(
"SSP completion validation",
()=>{

test(
"confirms SSP operational readiness",
()=>{

expect(
isSSPOperationallyReady({

lifecycleComplete:true,

sectionManagementComplete:true,

versioningComplete:true,

traceabilityComplete:true,

governanceComplete:true,

tenantIsolationComplete:true

})
)
.toBe(true)

}

)


test(
"validates SSP snapshots",
()=>{

expect(
isValidSSPSnapshot({

currentVersion:3,

snapshotVersion:3,

immutable:true

})
)
.toBe(true)

}

)

}
)
