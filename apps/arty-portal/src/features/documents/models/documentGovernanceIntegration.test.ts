import {
describe,
expect,
test
} from "vitest"

import {
isImmutableVersion
} from "./documentVersionPersistenceModel"

import {
requiresReason
} from "./documentGovernanceActionModel"


describe(
"Document governance persistence contracts",
()=>{

test(
"supports immutable versions",
()=>{

expect(
isImmutableVersion({

documentId:"doc1",

versionNumber:1,

contentHash:"abc",

createdBy:"user1",

createdAt:"today",

immutable:true

})
)
.toBe(true)

}

)


test(
"requires rejection reasons",
()=>{

expect(
requiresReason("Reject")
)
.toBe(true)

}

)

}
)
