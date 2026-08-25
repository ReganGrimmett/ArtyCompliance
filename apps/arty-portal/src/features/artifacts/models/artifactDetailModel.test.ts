import {
 describe,
 expect,
 test,
} from "vitest"

import {
 hasArtifactRelationships,
} from "./artifactRelationshipModel"


describe(
 "artifact relationships",
 ()=>{

 test(
  "detects connected artifacts",
  ()=>{

   expect(
    hasArtifactRelationships(
     {
      artifactId:"1",
      requirementCount:1,
      documentCount:0,
      evidenceCount:0,
      assessmentCount:0,
     },
    ),
   )
   .toBe(true)

  },
 )

 },
)
