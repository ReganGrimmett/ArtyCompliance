import {
describe,
expect,
test
} from "vitest"

import {
isMutationSuccessful
} from "./complianceWorkspaceMutationServiceModel"

import {
isSecurityError
} from "./complianceErrorHandlingModel"


describe(
"Compliance API integration completion",
()=>{


test(
"requires audit creation for mutations",
()=>{

expect(
isMutationSuccessful({

success:true,

auditCreated:true

})
)
.toBe(true)

}

)


test(
"identifies security failures",
()=>{

expect(
isSecurityError({

type:"TenantMismatch",

message:"Invalid tenant"

})
)
.toBe(true)

}

)

}
)
