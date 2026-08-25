import {
describe,
expect,
test,
} from "vitest"

import {
relationshipCount,
} from "./workspaceRelationshipModel"


describe(
"enterprise workspace relationships",
()=>{

test(
"counts relationships",
()=>{

expect(
relationshipCount({
frameworks:["F"],
requirements:["R"],
objectives:[],
documents:[],
artifacts:[],
evidence:[],
assessments:[],
findings:[],
poams:[]
})
)
.toBe(2)

}

)

}

)
