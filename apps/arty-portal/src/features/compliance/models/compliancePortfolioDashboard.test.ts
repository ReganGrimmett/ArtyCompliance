import {
describe,
expect,
test
} from "vitest"

import {
calculatePortfolioHealth
} from "./compliancePortfolioDashboardModel"


describe(
"Compliance portfolio dashboard",
()=>{

test(
"identifies healthy environments",
()=>{

expect(
calculatePortfolioHealth({

documentsTotal:10,
documentsNeedingReview:0,
artifactsTotal:10,
evidenceTotal:10,
evidenceMissing:0,
evidenceExpiring:0,
sspCompletionPercentage:100,
openFindings:0,
criticalFindings:0,
activeRemediations:0,
frameworksInUse:1

})
.status
)
.toBe("Healthy")

}


)

test(
"identifies critical environments",
()=>{

expect(
calculatePortfolioHealth({

documentsTotal:10,
documentsNeedingReview:5,
artifactsTotal:10,
evidenceTotal:10,
evidenceMissing:3,
evidenceExpiring:2,
sspCompletionPercentage:50,
openFindings:4,
criticalFindings:1,
activeRemediations:2,
frameworksInUse:1

})
.status
)
.toBe("Critical")

}

)

}
)
