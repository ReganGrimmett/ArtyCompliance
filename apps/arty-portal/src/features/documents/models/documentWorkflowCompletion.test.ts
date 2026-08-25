import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canPublish,
} from "./documentGovernanceWorkflowModel"


describe(
"document governance workflow",
()=>{

test(
"approved documents can publish",
()=>{

expect(
 canPublish("Approved")
)
.toBe(true)

}

)

}

)
