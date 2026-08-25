import {
describe,
expect,
test
} from "vitest"

import {
canAccessComplianceObject
} from "./complianceObjectAuthorizationModel"

import {
canModifyOwnedContent
} from "./providerOrganizationBoundaryModel"


describe(
"Compliance service security enforcement",
()=>{


test(
"enforces tenant and permission boundaries",
()=>{

expect(
canAccessComplianceObject({

actorId:"user1",

tenantId:"tenant1",

objectTenantId:"tenant1",

permissions:[
"Edit"
]

},
"Edit"
)
)
.toBe(true)

}

)


test(
"protects provider content",
()=>{

expect(
canModifyOwnedContent({

owner:"Provider",

requestedBy:"orgUser"

},
false
)
)
.toBe(false)

}

)

}
)
