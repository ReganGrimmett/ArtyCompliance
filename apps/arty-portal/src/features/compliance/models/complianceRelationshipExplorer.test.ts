import {
describe,
expect,
test
} from "vitest"

import {
getRelatedObjects
} from "./complianceRelationshipExplorerModel"


describe(
"Compliance relationship explorer",
()=>{

test(
"finds connected compliance objects",
()=>{

const result=getRelatedObjects(
{
nodes:[
{
id:"req1",
type:"Requirement",
name:"Requirement 1"
},
{
id:"doc1",
type:"Document",
name:"Policy"
}
],
edges:[
{
sourceId:"req1",
targetId:"doc1",
relationship:"supports"
}
]
},
"req1"
)


expect(result.length)
.toBe(1)

}

)

}
)
