import {
describe,
expect,
test,
} from "vitest"

import {
isSectionComplete,
} from "./sspSectionManagementModel"


describe(
"ssp workflow",
()=>{

test(
"completed sections are identified",
()=>{

expect(
isSectionComplete({
id:"1",
title:"Access Control",
order:1,
completion:100
})
)
.toBe(true)

}

)

}

)
