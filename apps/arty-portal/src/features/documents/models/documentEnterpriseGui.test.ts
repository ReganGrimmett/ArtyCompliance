import {
 describe,
 expect,
 test,
} from "vitest"

import {
 requiresDocumentAttention,
} from "./documentLibraryEnterpriseModel"


describe(
"document enterprise experience",
()=>{

test(
"detects attention documents",
()=>{

expect(
 requiresDocumentAttention({
  id:"1",
  name:"Policy",
  owner:"Provider",
  status:"Review",
  version:"1",
  lastModified:"today",
  needsReview:true,
  expiring:false
 })
)
.toBe(true)

}

)

}

)
