import {
describe,
expect,
test,
} from "vitest"

import {
isLifecycleComplete
} from "./step198LifecycleValidationModel"

import {
providerContentProtected,
organizationContentEditable
} from "./step198PermissionRegressionModel"

import {
allWorkspacesImplemented
} from "./step198WorkspaceCoverageModel"


describe(
"Step 198 final compliance workspace validation",
()=>{


test(
"complete compliance lifecycle exists",
()=>{

expect(
isLifecycleComplete({

framework:true,

requirements:true,

documents:true,

artifacts:true,

evidence:true,

ssp:true,

assessment:true,

findings:true,

poam:true

})
)
.toBe(true)

}

)


test(
"provider content remains protected",
()=>{

expect(
providerContentProtected({

owner:"Provider",

editable:false,

exportable:false

})
)
.toBe(true)

}

)


test(
"organization content remains editable",
()=>{

expect(
organizationContentEditable({

owner:"Organization",

editable:true,

exportable:false

})
)
.toBe(true)

}

)


test(
"all Step 198 workspaces exist",
()=>{

expect(
allWorkspacesImplemented({

documents:true,

artifacts:true,

evidence:true,

ssp:true,

findings:true,

poam:true,

frameworks:true

})
)
.toBe(true)

}

)


}

)
