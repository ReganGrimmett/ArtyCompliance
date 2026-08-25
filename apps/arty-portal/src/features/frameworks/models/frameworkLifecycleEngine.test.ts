import {
describe,
expect,
test
} from "vitest"

import {
canTransitionFramework
} from "./frameworkLifecycleModel"

import {
isRootFrameworkNode
} from "./frameworkHierarchyModel"


describe(
"Framework operational lifecycle",
()=>{

test(
"allows framework publishing",
()=>{

expect(
canTransitionFramework(
"Draft",
"Published"
)
)
.toBe(true)

}

)


test(
"validates hierarchy root",
()=>{

expect(
isRootFrameworkNode({

id:"f1",

frameworkId:"f1",

type:"Framework",

name:"NIST"

})
)
.toBe(true)

}

)

}
)
