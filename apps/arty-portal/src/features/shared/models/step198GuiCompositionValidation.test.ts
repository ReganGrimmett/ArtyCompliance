import {
describe,
expect,
test
} from "vitest"

import {
allWorkspacesAvailable
} from "./workspaceRegistryValidationModel"


describe(
"Step 198 GUI workspace composition validation",
()=>{

test(
"all compliance workspaces are registered",
()=>{

expect(
allWorkspacesAvailable([
{
name:"Documents",
available:true
},
{
name:"Artifacts",
available:true
},
{
name:"Evidence",
available:true
},
{
name:"SSP",
available:true
},
{
name:"Findings",
available:true
},
{
name:"POA&M",
available:true
},
{
name:"Frameworks",
available:true
}
])
)
.toBe(true)

}

)

}
)
