import {
describe,
expect,
test,
} from "vitest"

import {
isProtectedArtifact,
} from "./artifactOwnershipControlModel"


describe(
"artifact ownership protection",
()=>{

test(
"provider artifacts remain protected",
()=>{

expect(
isProtectedArtifact({
ownership:"Provider",
editable:false,
exportable:false
})
)
.toBe(true)

}

)

}
)
