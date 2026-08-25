import {
describe,
expect,
test
} from "vitest"

import {
searchCategories
} from "./searchModel"


describe(
"search model",
()=>{

test(
"contains compliance search categories",
()=>{

expect(
searchCategories.length
)
.toBe(8)

}

)

}
)
