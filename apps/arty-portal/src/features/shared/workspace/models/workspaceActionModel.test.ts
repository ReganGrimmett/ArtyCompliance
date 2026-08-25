import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canExecuteWorkspaceAction,
} from "./workspaceActionModel"


describe(
 "workspace actions",
 ()=>{

 test(
  "enabled actions execute",
  ()=>{

   expect(
    canExecuteWorkspaceAction(
     {
      id:"1",
      label:"Edit",
      enabled:true,
      permission:"edit",
     },
    ),
   )
   .toBe(true)

  },
 )

 },
)
