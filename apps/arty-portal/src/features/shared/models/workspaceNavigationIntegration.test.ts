import {
describe,
expect,
test,
} from "vitest"

import {
complianceWorkspaceRoutes
} from "./complianceWorkspaceRouteModel"


describe(
"compliance workspace navigation",
()=>{

test(
"all core compliance workspaces exist",
()=>{

expect(
complianceWorkspaceRoutes.length
)
.toBe(7)

}

)

}
)
