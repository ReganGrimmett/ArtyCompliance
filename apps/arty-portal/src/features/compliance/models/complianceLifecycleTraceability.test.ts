import {
describe,
expect,
test
} from "vitest"

import {
getConnectedNodes
} from "./complianceLifecycleTraceabilityModel"


describe(
"Compliance lifecycle traceability",
()=>{

test(
"connects evidence lifecycle objects",
()=>{

const result=getConnectedNodes(
{
nodes:[
{
id:"req1",
type:"Requirement",
name:"Requirement"
},
{
id:"doc1",
type:"Document",
name:"Policy"
}
],
relationships:[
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
