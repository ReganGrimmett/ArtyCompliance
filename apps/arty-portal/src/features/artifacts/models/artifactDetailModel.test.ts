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
     [
      {
       id:"relationship-001",
       artifactId:"1",
       type:"Assessment",
       name:"Assessment A",
       details:"Linked assessment relationship.",
       status:"Active",
      },
     ],
    ),
   )
   .toBe(true)

  },
 )

 },
)

