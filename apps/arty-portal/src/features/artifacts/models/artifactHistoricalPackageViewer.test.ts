import {
describe,
expect,
test
} from "vitest"

import {
createHistoricalArtifactPackageView
} from "./artifactHistoricalPackageViewerModel"


describe(
"Historical artifact package contracts",
()=>{


test(
"creates a released historical package as read only",
()=>{

const result =
createHistoricalArtifactPackageView({

packageId:"package-1",

artifactId:"artifact-1",

assessmentId:"assessment-1",

state:"Released",

capturedAt:"2026-09-02",

readOnly:true,

artifacts:[

{
artifactId:"artifact-1",
artifactVersionId:"version-1",
artifactName:"Security Policy",
versionLabel:"v2",
capturedAt:"2026-09-02",
readOnly:true
}

]

})


expect(
result.readOnly
)
.toBe(true)


expect(
result.state
)
.toBe("Released")


expect(
result.artifacts[0].artifactVersionId
)
.toBe("version-1")

}

)



test(
"creates an archived historical package as read only",
()=>{

const result =
createHistoricalArtifactPackageView({

packageId:"package-2",

artifactId:"artifact-2",

assessmentId:"assessment-2",

state:"Archived",

capturedAt:"2026-09-02",

readOnly:true,

artifacts:[]

})


expect(
result.state
)
.toBe("Archived")


expect(
result.readOnly
)
.toBe(true)

}

)

}
)

