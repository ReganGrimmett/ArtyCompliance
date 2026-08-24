import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canEditDocument,
} from "./documentPermissionModel"


describe(
 "document permission model",
 ()=>{

  test(
   "allows editing when permission exists",
   ()=>{
    expect(
      canEditDocument(
        {
          canView:true,
          canEdit:true,
          canApprove:false,
        },
      ),
    )
    .toBe(true)
   },
  )

 },
)
