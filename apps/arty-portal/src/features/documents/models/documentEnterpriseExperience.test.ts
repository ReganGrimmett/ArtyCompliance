import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canMoveDocumentForward,
} from "./documentReviewWorkflowModel"


describe(
 "document workflow",
 ()=>{

 test(
  "draft can enter review",
  ()=>{

   expect(
    canMoveDocumentForward(
     "Draft",
     "Review",
    ),
   )
   .toBe(true)

  },
 )

 },
)
