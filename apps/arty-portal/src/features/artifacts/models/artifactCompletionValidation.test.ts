import {
describe,
expect,
test
} from "vitest"

import {
isArtifactOperationallyReady
} from "./artifactCompletionReadinessModel"

import {
canArtifactSupportAssessment
} from "./artifactWorkflowValidationModel"


describe(
"Artifact completion validation",
()=>{

test(
"confirms artifact operational readiness",
()=>{

expect(
isArtifactOperationallyReady({

lifecycleComplete:true,

providerProtectionComplete:true,

collectionWorkflowComplete:true,

evidencePackageComplete:true,

automationComplete:true,

tenantBoundaryComplete:true

})
)
.toBe(true)

}

)


test(
"requires validated workflow before assessment use",
()=>{

expect(
canArtifactSupportAssessment({

definitionPublished:true,

collectionAssigned:true,

evidenceValidated:true,

automationCompleted:false

})
)
.toBe(true)

}

)

}
)
