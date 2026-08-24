import {
 describe,
 expect,
 test,
} from "vitest"

import {
 createDocumentWorkspaceRouteState,
} from "./documentWorkspaceRouteModel"


describe(
 "document workspace route model",
 ()=>{

  test(
   "creates route state",
   ()=>{

    expect(
      createDocumentWorkspaceRouteState(
        {
          documentId:"doc-1",
          section:"overview",
        },
      )
      .documentId,
    )
    .toBe("doc-1")

   },
  )

 },
)
