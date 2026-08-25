import {
describe,
expect,
test
} from "vitest"

import {
isValidFrameworkImport
} from "./frameworkImportModel"

import {
hasComplianceUsage
} from "./frameworkTraceabilityModel"


describe(
"Framework import and mapping engine",
()=>{

test(
"validates framework imports",
()=>{

expect(
isValidFrameworkImport({

frameworkName:"NIST",

source:"Library",

version:"1.0",

importedBy:"user1"

})
)
.toBe(true)

}

)


test(
"detects framework usage",
()=>{

expect(
hasComplianceUsage({

frameworkId:"f1",

requirementId:"r1",

artifactCount:2,

documentCount:1,

evidenceCount:5,

assessmentCount:1

})
)
.toBe(true)

}

)

}
)
