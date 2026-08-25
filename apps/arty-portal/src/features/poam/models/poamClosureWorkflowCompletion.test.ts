import {
describe,
expect,
test,
} from "vitest"

import {
canClosePOAM,
} from "./poamClosureWorkflowModel"


describe(
"poam closure",
()=>{

test(
"complete validated poam can close",
()=>{

expect(
canClosePOAM({
state:"Completed",
evidenceAttached:true,
validated:true
})
)
.toBe(true)

}

)

}

)
