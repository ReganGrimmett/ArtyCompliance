import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canTransitionPOAM,
} from "./poamLifecycleModel"


describe(
 "poam lifecycle",
 ()=>{

 test(
  "poam progresses to validation",
  ()=>{

   expect(
    canTransitionPOAM(
     "In Progress",
     "Validation",
    ),
   )
   .toBe(true)

  },
 )

 },
)
