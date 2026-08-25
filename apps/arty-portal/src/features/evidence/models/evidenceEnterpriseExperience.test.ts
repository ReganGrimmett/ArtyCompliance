import {
describe,
expect,
test,
} from "vitest"

import {
isValidated,
} from "./evidenceValidationWorkspaceModel"


describe(
"evidence validation workflow",
()=>{

test(
"valid evidence can support assessment",
()=>{

expect(
isValidated({
state:"Valid",
reviewer:"reviewer"
})
)
.toBe(true)

}

)

}

)
