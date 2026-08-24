import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canPublishDocument,
} from "./documentApprovalModel"


describe(
 "document governance",
 ()=>{

 test(
  "only approved documents publish",
  ()=>{

   expect(
    canPublishDocument(
     {
      status:"Approved",
     },
    ),
   )
   .toBe(true)

  },
 )

 },
)
