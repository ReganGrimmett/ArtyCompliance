import { describe, expect, it } from "vitest"

import {
 filterAssessmentPortfolio,
} from "./assessmentPortfolioModel"


describe(
 "assessmentPortfolioModel",
 ()=>{

 it(
 "filters assessments",
 ()=>{

 const result =
 filterAssessmentPortfolio(
 [
 {
 id:"1",
 name:"A",
 organizationName:"Org",
 framework:"CMMC",
 lifecycleStatus:"Preparation",
 progress:50,
 assignedResources:1,
 }
 ],
 {
 search:"Org"
 }
 )

 expect(result).toHaveLength(1)

 })

})
