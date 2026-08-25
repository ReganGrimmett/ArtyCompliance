import {
describe,
expect,
test
} from "vitest"

import {
calculateEvidenceHealth
} from "./evidenceHealthModel"


describe(
"Evidence health engine",
()=>{

test(
"detects missing evidence",
()=>{

expect(
calculateEvidenceHealth({

required:true,

submitted:false,

validated:false,

expired:false

})
)
.toBe("Missing")

}

)

}
)
