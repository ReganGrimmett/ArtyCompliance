import {
describe,
expect,
test
} from "vitest"

import {
isFrameworkOperationallyReady
} from "./frameworkCompletionReadinessModel"

import {
isHierarchyComplete
} from "./frameworkHierarchyValidationModel"


describe(
"Framework completion validation",
()=>{


test(
"confirms framework readiness",
()=>{

expect(
isFrameworkOperationallyReady({

lifecycleComplete:true,

hierarchyComplete:true,

importComplete:true,

mappingComplete:true,

versioningComplete:true,

usageTrackingComplete:true,

tenantIsolationComplete:true

})
)
.toBe(true)

}

)


test(
"validates framework hierarchy",
()=>{

expect(
isHierarchyComplete({

frameworkExists:true,

domainsMapped:true,

controlsMapped:true,

requirementsMapped:true,

objectivesMapped:true

})
)
.toBe(true)

}

)

}
)
