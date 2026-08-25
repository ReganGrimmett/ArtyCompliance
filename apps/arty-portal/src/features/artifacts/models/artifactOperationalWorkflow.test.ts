import {
describe,
expect,
test,
} from "vitest"

import {
isProtectedArtifact,
} from "./artifactProviderProtectionModel"


describe(
"artifact protection",
()=>{

test(
"provider protected artifacts remain protected",
()=>{

expect(
isProtectedArtifact({
providerOwned:true,
protectedContent:true
})
)
.toBe(true)

}

)

}

)
