import {
describe,
expect,
test,
} from "vitest"

import {
isSubmitted,
} from "./evidenceSubmissionWorkflowModel"


describe(
"evidence operational workflow",
()=>{

test(
"submitted evidence enters review",
()=>{

expect(
isSubmitted({
id:"1",
artifactId:"artifact",
owner:"user",
state:"Submitted"
})
)
.toBe(true)

}

)

}

)
