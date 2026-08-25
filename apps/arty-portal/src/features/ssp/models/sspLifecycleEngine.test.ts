import {
describe,
expect,
test
} from "vitest"

import {
canTransitionSSP
} from "./sspLifecycleModel"

import {
isImmutableSSPVersion
} from "./sspVersionSnapshotModel"


describe(
"SSP lifecycle engine",
()=>{

test(
"allows SSP review submission",
()=>{

expect(
canTransitionSSP(
"Draft",
"Review"
)
)
.toBe(true)

}

)


test(
"supports immutable snapshots",
()=>{

expect(
isImmutableSSPVersion({

sspId:"ssp1",

version:1,

createdBy:"user1",

createdAt:"today",

immutable:true,

sectionCount:10

})
)
.toBe(true)

}

)

}
)
