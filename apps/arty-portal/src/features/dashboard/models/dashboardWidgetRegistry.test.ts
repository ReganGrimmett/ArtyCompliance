import {
describe,
expect,
test
} from "vitest"

import {
dashboardWidgets
} from "./dashboardWidgetRegistry"


describe(
"dashboard widget registry",
()=>{

test(
"contains dashboard widgets",
()=>{

expect(
dashboardWidgets.length
)
.toBeGreaterThan(0)

}

)

}
)
