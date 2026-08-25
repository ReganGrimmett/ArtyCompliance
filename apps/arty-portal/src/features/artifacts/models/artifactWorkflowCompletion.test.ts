import {
describe,
expect,
test,
} from "vitest"

import {
isProviderProtected,
} from "./artifactOwnershipModel"


describe(
"artifact ownership protection",
()=>{

test(
"provider artifacts remain protected",
()=>{

expect(
isProviderProtected({
ownership:"Provider",
protected:true
})
)
.toBe(true)

}

)

}

)
