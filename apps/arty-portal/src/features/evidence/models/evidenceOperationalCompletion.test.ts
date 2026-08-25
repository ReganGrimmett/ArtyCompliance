import {
describe,
expect,
test
} from "vitest"

import {
hasEvidenceHistory
} from "./evidenceHistoryModel"

import {
isAssessmentEvidenceReady
} from "./evidenceAssessmentReadinessModel"


describe(
"Evidence operational completion",
()=>{

test(
"tracks evidence history",
()=>{

expect(
hasEvidenceHistory([
{
evidenceId:"e1",
action:"Validated",
actorId:"user1",
timestamp:"today"
}
])
)
.toBe(true)

}

)


test(
"validates assessment readiness",
()=>{

expect(
isAssessmentEvidenceReady({

assessmentId:"a1",

requiredEvidence:5,

validatedEvidence:5,

missingEvidence:0

})
)
.toBe(true)

}

)

}
)
