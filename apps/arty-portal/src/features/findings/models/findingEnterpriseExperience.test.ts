import {
 describe,
 expect,
 test,
} from "vitest"

import {
 canTransitionFinding,
} from "./findingLifecycleModel"


describe(
 "finding lifecycle",
 ()=>{

 test(
  "finding can move to remediation",
  ()=>{

   expect(
    canTransitionFinding(
     "Assigned",
     "Remediation",
    ),
   )
   .toBe(true)

  },
 )

 },
)
