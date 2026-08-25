import {
describe,
expect,
test,
} from "vitest"

import {
hasImplementationStatement,
} from "./sspStatementWorkspaceModel"


describe(
"ssp statement workspace",
()=>{

test(
"statement contains implementation content",
()=>{

expect(
hasImplementationStatement({
id:"1",
requirement:"AC",
objective:"a",
statement:"Implemented",
owner:"owner"
})
)
.toBe(true)

}

)

}

)
