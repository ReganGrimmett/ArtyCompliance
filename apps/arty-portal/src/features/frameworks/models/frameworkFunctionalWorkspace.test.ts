import {
describe,
expect,
test,
} from "vitest"

import {
isPublished,
} from "./frameworkVersionLifecycleModel"


describe(
"framework lifecycle",
()=>{

test(
"published frameworks are available",
()=>{

expect(
isPublished({
version:"1.0",
state:"Published"
})
)
.toBe(true)

}

)

}
)
