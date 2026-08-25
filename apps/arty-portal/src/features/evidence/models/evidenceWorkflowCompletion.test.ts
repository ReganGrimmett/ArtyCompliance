import {
 describe,
 expect,
 test,
} from "vitest"

import {
 isEvidenceSubmitted,
} from "./evidenceRequestWorkflowModel"


describe(
"evidence workflow",
()=>{

test(
"submitted evidence enters review flow",
()=>{

expect(
 isEvidenceSubmitted({
  id:"1",
  artifactId:"a1",
  owner:"User",
  dueDate:"today",
  state:"Submitted"
 })
)
.toBe(true)

}

)

}

)
