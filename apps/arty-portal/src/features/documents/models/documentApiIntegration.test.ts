import {
describe,
expect,
test
} from "vitest"

import {
belongsToTenant
} from "./documentAuditIntegrationModel"

import {
isValidDocumentCommand
} from "./documentCommandModel"


describe(
"Document API contracts",
()=>{

test(
"validates tenant boundary",
()=>{

expect(
belongsToTenant(
{
tenantId:"tenant1",
documentId:"doc1"
},
"tenant1"
)
)
.toBe(true)

}

)


test(
"validates commands",
()=>{

expect(
isValidDocumentCommand(
"PublishDocument"
)
)
.toBe(true)

}

)

}
)
