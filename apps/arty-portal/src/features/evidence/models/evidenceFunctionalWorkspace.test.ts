import {
describe,
expect,
test,
} from "vitest"

import {
isValidated,
} from "./evidenceValidationWorkflowModel"


describe(
"evidence validation workflow",
()=>{

test(
"validated evidence is usable",
()=>{

expect(
isValidated({
state:"Validated",
reviewer:"reviewer"
})
)
.toBe(true)

}

)

}
)
