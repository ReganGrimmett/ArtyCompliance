import {
describe,
expect,
test,
} from "vitest"

import {
isCompleteWorkspace,
} from "./documentWorkspaceCompositionModel"


describe(
"document workspace composition",
()=>{

test(
"all workspace areas are available",
()=>{

expect(
isCompleteWorkspace({
overview:true,
editor:true,
relationships:true,
governance:true,
history:true
})
)
.toBe(true)

}

)

}

)
