import {
describe,
expect,
test
} from "vitest"

import {
canTransitionEvidence
} from "./evidenceLifecycleModel"

import {
isEvidenceValidated
} from "./evidenceValidationModel"


describe(
"Evidence lifecycle engine",
()=>{

test(
"allows submission workflow",
()=>{

expect(
canTransitionEvidence(
"Requested",
"Submitted"
)
)
.toBe(true)

}

)


test(
"accepts validated evidence",
()=>{

expect(
isEvidenceValidated({

evidenceId:"e1",

reviewerId:"user1",

approved:true

})
)
.toBe(true)

}

)

}
)
