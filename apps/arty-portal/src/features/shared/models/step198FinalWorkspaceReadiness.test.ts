import {
describe,
expect,
test
} from "vitest"

import {
isStep198Ready
} from "./step198FinalWorkspaceReadinessModel"


describe(
"Step 198 final workspace readiness",
()=>{

test(
"all compliance workspace capabilities are available",
()=>{

expect(
isStep198Ready({

documents:true,

artifacts:true,

evidence:true,

ssp:true,

findings:true,

poam:true,

frameworks:true,

relationships:true,

permissions:true

})
)
.toBe(true)

}

)

}
)
