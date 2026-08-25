import {
describe,
expect,
test
} from "vitest"

import {
validateDocumentTransition
} from "./documentWorkflowServiceModel"

import {
canPublishDocument
} from "./documentPublishingPolicyModel"


describe(
"Document workflow service",
()=>{

test(
"allows valid review transition",
()=>{

expect(
validateDocumentTransition({

documentId:"doc1",

actorId:"user1",

currentState:"Draft",

requestedState:"Review"

})
.success
)
.toBe(true)

}

)


test(
"requires approval before publishing",
()=>{

expect(
canPublishDocument({

reviewComplete:true,

approved:false

})
)
.toBe(false)

}

)

}
)
