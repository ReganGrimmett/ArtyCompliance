import {
describe,
expect,
test
} from "vitest"

import {
evidenceCoveragePercentage
} from "./evidenceCoverageReadModel"

import {
complianceHealthScore
} from "./complianceHealthReadModel"


describe(
"Compliance graph read models",
()=>{


test(
"calculates evidence coverage",
()=>{

expect(
evidenceCoveragePercentage({

totalRequired:10,

validated:8,

missing:2,

expired:0

})
)
.toBe(80)

}

)


test(
"calculates compliance health",
()=>{

expect(
complianceHealthScore({

requirements:10,

coveredRequirements:10,

validatedEvidence:10,

openFindings:0

})
)
.toBe(100)

}

)

}
)
