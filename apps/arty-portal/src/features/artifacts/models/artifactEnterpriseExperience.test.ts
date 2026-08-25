import {
describe,
expect,
test,
} from "vitest"

import {
isProviderProtected,
} from "./artifactOwnershipPresentationModel"


describe(
"artifact provider protection",
()=>{

test(
"provider content cannot be exported",
()=>{

expect(
isProviderProtected({
ownership:"Provider Managed",
editable:false,
exportable:false
})
)
.toBe(true)

}

)

}

)
