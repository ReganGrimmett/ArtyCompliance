import {
describe,
expect,
test
} from "vitest"

import {
requiresComplianceAttention,
hasComplianceRisk
} from "./complianceWorkspaceOperationalStateModel"

describe(
"Compliance workspace operational states",
()=>{

test(
"identifies review required objects",
()=>{

expect(
requiresComplianceAttention({
documentId:"doc1",
state:"Review",
version:1,
requiresReview:true
})
)
.toBe(true)

}


)

test(
"identifies compliance risk",
()=>{

expect(
hasComplianceRisk({
documentsNeedingReview:1,
missingEvidence:0,
expiredEvidence:0,
openFindings:0,
unresolvedRemediation:0
})
)
.toBe(true)

}

)

}
)
