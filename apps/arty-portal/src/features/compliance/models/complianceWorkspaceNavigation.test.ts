import {
describe,
expect,
test
} from "vitest"

import {
createWorkspaceTarget
} from "./complianceWorkspaceNavigationModel"


describe(
"Compliance workspace navigation",
()=>{

test(
"creates workspace navigation targets",
()=>{

const target=createWorkspaceTarget({

workspace:"documents",

filter:"NeedsReview"

})


expect(
target.path
)
.toBe("/documents")


expect(
target.context.filter
)
.toBe("NeedsReview")

}

)

}
)
