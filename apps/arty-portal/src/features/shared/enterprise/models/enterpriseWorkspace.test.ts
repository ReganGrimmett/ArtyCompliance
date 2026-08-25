import {
 describe,
 expect,
 test,
} from "vitest"

import {
 hasWorkspaceTabs,
} from "./enterpriseWorkspaceModel"


describe(
"enterprise workspace",
()=>{

test(
"workspace supports tabs",
()=>{

expect(
 hasWorkspaceTabs({
  id:"1",
  title:"Workspace",
  tabs:[
   "Overview",
   "History"
  ]
 })
)
.toBe(true)

}

)

}

)
