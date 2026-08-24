import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canTransitionDocument,
} from "./documentLifecycleModel"


describe(
 "document lifecycle",
 ()=>{

 test(
  "allows draft review transition",
  ()=>{

   expect(
    canTransitionDocument(
     "Draft",
     "Review",
    ),
   )
   .toBe(true)

  },
 )

 },
)
