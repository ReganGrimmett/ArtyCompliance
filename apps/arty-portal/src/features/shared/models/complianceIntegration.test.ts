import {
describe,
expect,
test,
} from "vitest"

import {
hasTraceabilityChain,
} from "./complianceObjectRelationshipGraphModel"


describe(
"compliance lifecycle traceability",
()=>{

test(
"connects compliance objects",
()=>{

expect(
hasTraceabilityChain({
frameworks:["CMMC"],
requirements:["AC-1"],
objectives:["a"],
documents:["SSP"],
artifacts:["Artifact"],
evidence:["Evidence"],
ssps:["SSP"],
assessments:["Assessment"],
findings:["Finding"],
poams:["POAM"]
})
)
.toBe(true)

}

)

}

)
