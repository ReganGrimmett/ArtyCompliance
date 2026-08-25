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
"published versions are active",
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
