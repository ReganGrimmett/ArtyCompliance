import {
describe,
expect,
test,
} from "vitest"

import {
canPublish,
} from "./documentGovernanceStateMachineModel"


describe(
"document governance",
()=>{

test(
"approved documents publish",
()=>{

expect(
canPublish("Approved")
)
.toBe(true)

}

)

}

)
