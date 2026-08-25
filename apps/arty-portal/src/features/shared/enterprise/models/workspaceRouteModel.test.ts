import {
 describe,
 expect,
 test,
} from "vitest"

import {
 isEnterpriseWorkspaceRoute,
} from "./workspaceRouteModel"


describe(
"enterprise workspace routes",
()=>{

test(
"recognizes workspace routes",
()=>{

expect(
 isEnterpriseWorkspaceRoute(
  "documents"
 )
)
.toBe(true)

}

)

}

)
