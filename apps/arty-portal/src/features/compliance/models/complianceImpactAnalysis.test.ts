import {
describe,
expect,
test
} from "vitest"

import {
hasImpact
} from "./complianceImpactPropagationModel"

import {
requiresComplianceReview
} from "./complianceChangeImpactModel"


describe(
"Compliance impact analysis",
()=>{

test(
"detects impacted objects",
()=>{

expect(
hasImpact({

sourceId:"req1",

impactedObjects:[
{
id:"doc1",
type:"Document",
relationship:"Supports"
}
]

})
)
.toBe(true)

}

)


test(
"flags compliance review",
()=>{

expect(
requiresComplianceReview({

changeType:"RequirementUpdated",

objectId:"req1",

requiresReview:true

})
)
.toBe(true)

}

)

}
)
