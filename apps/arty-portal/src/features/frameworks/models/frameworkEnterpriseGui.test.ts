import {
 describe,
 expect,
 test,
} from "vitest"

import {
 frameworkHasUsage,
} from "./frameworkEnterpriseLibraryModel"


describe(
"framework enterprise gui",
()=>{

test(
"framework usage detected",
()=>{

expect(
 frameworkHasUsage({
  id:"1",
  name:"Framework",
  version:"1",
  owner:"Provider",
  status:"Published",
  requirementCount:100,
  assessmentCount:2
 })
)
.toBe(true)

}

)

}

)
