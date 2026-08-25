import {
describe,
expect,
test
} from "vitest"

import {
canStoreArtifactInOrganizationRepository
} from "./artifactIpEnforcementModel"

import {
calculateArtifactReadiness
} from "./artifactReadinessScoreModel"


describe(
"Artifact operational validation",
()=>{

test(
"blocks provider content storage transfer",
()=>{

expect(
canStoreArtifactInOrganizationRepository({

providerOwned:true,

organizationStorageAllowed:true,

exportAllowed:false

})
)
.toBe(false)

}

)


test(
"calculates artifact readiness",
()=>{

expect(
calculateArtifactReadiness({

definitionAvailable:true,

versionCurrent:true,

evidenceConnected:true,

validationComplete:true

})
)
.toBe(100)

}

)

}
)
