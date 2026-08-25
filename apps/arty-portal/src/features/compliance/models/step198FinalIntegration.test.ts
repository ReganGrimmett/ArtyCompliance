import {
describe,
expect,
test,
} from "vitest"

import {
hasComplianceChain,
} from "./complianceRelationshipGraphModel"

import {
isProviderProtected,
} from "./complianceOwnershipBoundaryModel"


describe(
"step 198 compliance integration",
()=>{


test(
"compliance lifecycle connects",
()=>{

expect(
hasComplianceChain({
frameworks:["CMMC"],
requirements:["AC"],
objectives:["a"],

artifacts:["Artifact"],
evidence:["Evidence"],
assessments:["Assessment"],
findings:["Finding"],
poam:["POAM"]
})
)
.toBe(true)

}


)


test(
"provider IP remains protected",
()=>{

expect(
isProviderProtected({
owner:"Provider",
editable:false,
exportable:false
})
)
.toBe(true)

}

)


}

)
