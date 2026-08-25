import {
describe,
expect,
test
} from "vitest"

import {
hasSSPTraceability
} from "./sspTraceabilityModel"

import {
canPublishSSP
} from "./sspPublishingPolicyModel"


describe(
"SSP traceability and governance",
()=>{

test(
"supports SSP relationships",
()=>{

expect(
hasSSPTraceability({

sspId:"ssp1",

targetId:"req1",

targetType:"Requirement"

})
)
.toBe(true)

}

)


test(
"requires governance before publishing",
()=>{

expect(
canPublishSSP({

reviewComplete:true,

approved:true,

versionCreated:true

})
)
.toBe(true)

}

)

}
)
