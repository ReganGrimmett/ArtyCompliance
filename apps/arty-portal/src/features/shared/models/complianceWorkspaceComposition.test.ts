import {
describe,
expect,
test
} from "vitest"

import {
workspaceCompositions
} from "./complianceWorkspaceCompositionModel"


describe(
"Step 198 workspace composition",
()=>{

test(
"all compliance workspaces have composition surfaces",
()=>{

expect(
workspaceCompositions.length
)
.toBe(7)

expect(
workspaceCompositions.every(
x=>x.surfaces.length>0
)
)
.toBe(true)

}

)

}
)
