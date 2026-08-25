import {
describe,
expect,
test
} from "vitest"

import {
getLifecycleCompletion
} from "./complianceLifecycleExperienceModel"

import {
totalAttentionItems
} from "./complianceWorkspaceOverviewModel"


describe(
"Step 198 final compliance experience",
()=>{

test(
"calculates lifecycle completion",
()=>{

expect(
getLifecycleCompletion({

stages:[

{
name:"Framework",
objectType:"Framework",
count:1,
status:"Complete"
},

{
name:"Evidence",
objectType:"Evidence",
count:10,
status:"Complete"
},

{
name:"Findings",
objectType:"Finding",
count:2,
status:"Attention"
}

]

})
)
.toBe(67)

}

)


test(
"calculates workspace attention",
()=>{

expect(
totalAttentionItems({

cards:[

{
workspace:"Documents",
items:10,
attentionItems:2
},

{
workspace:"Evidence",
items:20,
attentionItems:3
}

]

})
)
.toBe(5)

}

)

}
)
