import {
describe,
expect,
test
} from "vitest"

import {
hasContextItems
} from "./workspaceContextPanelModel"

import {
totalRelationships
} from "./workspaceRelationshipPanelModel"


describe(
"Compliance workspace composition",
()=>{

test(
"supports workspace context",
()=>{

expect(
hasContextItems({

objectType:"Document",

objectId:"doc1",

items:[
{
label:"Owner",
value:"User"
}
]

})
)
.toBe(true)

}

)


test(
"calculates relationships",
()=>{

expect(
totalRelationships({

relationships:[
{
relationshipType:"Evidence",
count:3
},
{
relationshipType:"Finding",
count:2
}

]

})
)
.toBe(5)

}

)

}
)
