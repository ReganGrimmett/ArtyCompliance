import {
describe,
expect,
test,
} from "vitest"

import {
canImportFramework,
} from "./frameworkImportWorkflowModel"


describe(
"framework import workflow",
()=>{

test(
"valid frameworks can import",
()=>{

expect(
canImportFramework({
duplicateFound:false,
hierarchyValid:true,
requiredFieldsValid:true
})
)
.toBe(true)

}

)

}

)
