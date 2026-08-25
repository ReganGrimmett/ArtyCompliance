import {
describe,
expect,
test,
} from "vitest"

import {
canCloseFinding,
} from "./findingWorkflowModel"


describe(
"finding workflow",
()=>{

test(
"validation findings can close",
()=>{

expect(
canCloseFinding({
id:"1",
state:"Validation"
})
)
.toBe(true)

}

)

}

)
