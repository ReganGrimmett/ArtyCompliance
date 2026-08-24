import {
 describe,
 expect,
 test,
} from "vitest"

import {
 matchesDocumentFilter,
} from "./documentLibraryFilterModel"


describe(
 "document library filtering",
 ()=>{

 test(
  "filters by status",
  ()=>{

   expect(
    matchesDocumentFilter(
     {
      name:"Policy",
      status:"Approved",
     },
     {
      status:"Approved",
     },
    ),
   )
   .toBe(true)

  },
 )

 },
)
