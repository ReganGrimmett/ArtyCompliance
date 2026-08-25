import {
describe,
expect,
test,
} from "vitest"

import {
hasSavedView,
} from "./documentLibraryEnterpriseViewModel"


describe(
"document library enterprise views",
()=>{

test(
"saved views contain filters",
()=>{

expect(
hasSavedView({
id:"1",
name:"Review",
filters:["status"],
columns:["name"]
})
)
.toBe(true)

}

)

}

)
