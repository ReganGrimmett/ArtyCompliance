import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canAccessDocumentEditor,
} from "./documentWorkspaceCapabilityModel"


describe(
 "document workspace capabilities",
 ()=>{

 test(
  "editor requires edit permission",
  ()=>{

   expect(
    canAccessDocumentEditor(
     {
      canView:true,
      canEdit:true,
      canApprove:false,
      canPublish:false,
     },
    ),
   )
   .toBe(true)

  },
 )

 },
)
