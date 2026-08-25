import {
describe,
expect,
test
} from "vitest"

import {
canReleaseEvidencePackage
} from "./artifactEvidencePackageModel"

import {
generatedEvidenceExists
} from "./artifactAutomationExecutionModel"


describe(
"Artifact evidence package integration",
()=>{

test(
"requires validation before release",
()=>{

expect(
canReleaseEvidencePackage(
"Validated"
)
)
.toBe(true)

}

)


test(
"recognizes generated evidence",
()=>{

expect(
generatedEvidenceExists({

executionId:"e1",

jobId:"j1",

startedAt:"today",

success:true,

generatedEvidenceCount:2

})
)
.toBe(true)

}

)

}
)
