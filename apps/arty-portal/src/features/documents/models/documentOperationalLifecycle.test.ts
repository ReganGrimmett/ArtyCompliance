import {
describe,
expect,
test
} from "vitest"

import {
canTransitionDocument
} from "./documentOperationalLifecycleModel"

describe(
"Document operational lifecycle",
()=>{

test(
"allows draft review transition",
()=>{

expect(
canTransitionDocument(
"Draft",
"Review"
)
)
.toBe(true)

}

)

test(
"blocks invalid transitions",
()=>{

expect(
canTransitionDocument(
"Draft",
"Published"
)
)
.toBe(false)

}

)

}
)
