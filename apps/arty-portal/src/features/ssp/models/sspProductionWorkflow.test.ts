import {
describe,
expect,
test,
} from "vitest"

import {
canPublish,
} from "./sspReviewWorkflowModel"


describe(
"ssp review workflow",
()=>{

test(
"approved SSP can publish",
()=>{

expect(
canPublish("Approved")
)
.toBe(true)

}

)

}

)
