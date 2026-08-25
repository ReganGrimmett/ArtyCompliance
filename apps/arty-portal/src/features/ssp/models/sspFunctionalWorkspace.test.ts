import {
describe,
expect,
test,
} from "vitest"

import {
hasStatement,
} from "./sspStatementModel"


describe(
"ssp statement workflow",
()=>{

test(
"statement contains implementation content",
()=>{

expect(
hasStatement({
id:"1",
sectionId:"AC",
requirementId:"3.1.1",
objectiveId:"a",
content:"Access is managed through Entra ID",
owner:"Security"
})
)
.toBe(true)

}

)

}
)
