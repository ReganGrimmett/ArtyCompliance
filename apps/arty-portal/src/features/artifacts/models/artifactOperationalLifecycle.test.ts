import {
describe,
expect,
test
} from "vitest"

import {
canTransitionArtifact
} from "./artifactOperationalLifecycleModel"

import {
isProviderProtected
} from "./artifactProviderProtectionModel"


describe(
"Artifact operational lifecycle",
()=>{

test(
"allows publishing artifacts",
()=>{

expect(
canTransitionArtifact(
"Draft",
"Published"
)
)
.toBe(true)

}

)


test(
"protects provider artifacts",
()=>{

expect(
isProviderProtected({

artifactId:"a1",

providerOwned:true,

organizationOwned:false

})
)
.toBe(true)

}

)

}
)
