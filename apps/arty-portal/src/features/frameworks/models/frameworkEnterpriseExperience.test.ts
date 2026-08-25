import {
describe,
expect,
test,
} from "vitest"

import {
isPublished,
} from "./frameworkVersionExperienceModel"


describe(
"framework enterprise lifecycle",
()=>{

test(
"published framework versions are available",
()=>{

expect(
isPublished({
version:"1.0",
status:"Published"
})
)
.toBe(true)

}

)

}

)
