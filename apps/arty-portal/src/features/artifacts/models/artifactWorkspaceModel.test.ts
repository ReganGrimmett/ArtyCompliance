import {
 describe,
 expect,
 test,
} from "vitest"

import {
 isProviderArtifact,
} from "./artifactWorkspaceModel"


describe(
 "artifact ownership",
 ()=>{

 test(
  "provider artifacts remain provider controlled",
  ()=>{

   expect(
    isProviderArtifact(
     {
      artifactId:"1",
      name:"Template",
      ownership:"Provider",
      status:"Active",
      version:"1",
     },
    ),
   )
   .toBe(true)

  },
 )

 },
)
