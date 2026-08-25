import {
describe,
expect,
test
} from "vitest"

import {
isValidComplianceCommand
} from "./complianceCommandContractModel"

import {
isAuditEventValid
} from "./complianceAuditIntegrationContractModel"


describe(
"Compliance API integration contracts",
()=>{


test(
"validates compliance commands",
()=>{

expect(
isValidComplianceCommand({

tenantId:"tenant1",

actorId:"user1",

objectId:"doc1",

command:"Publish"

})
)
.toBe(true)

}

)


test(
"validates audit events",
()=>{

expect(
isAuditEventValid({

tenantId:"tenant1",

actorId:"user1",

objectId:"req1",

action:"Update",

timestamp:"today"

})
)
.toBe(true)

}

)

}
)
