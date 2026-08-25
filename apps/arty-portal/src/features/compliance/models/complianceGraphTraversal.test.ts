import {
describe,
expect,
test
} from "vitest"

import {
hasRelationshipPath
} from "./complianceRelationshipGraphModel"

import {
calculateImpact
} from "./complianceImpactAnalysisModel"


describe(
"Compliance traceability graph",
()=>{


test(
"detects compliance relationships",
()=>{

expect(
hasRelationshipPath({

nodes:[],

edges:[
{
sourceId:"req1",

sourceType:"Requirement",

targetId:"e1",

targetType:"Evidence",

relationship:"Supports"
}
]

})
)
.toBe(true)

}

)


test(
"calculates affected objects",
()=>{

expect(
calculateImpact({

nodes:[],

edges:[
{
sourceId:"req1",

sourceType:"Requirement",

targetId:"doc1",

targetType:"Document",

relationship:"Supports"
}
]

},
"req1"
)
.affectedObjects
)
.toBe(1)

}

)

}
)
