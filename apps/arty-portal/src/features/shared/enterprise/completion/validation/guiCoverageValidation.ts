export interface GUICoverageCheck {

area:string

mapped:boolean

}



export const guiCoverageChecks:

GUICoverageCheck[]=[

{
area:"Dashboard",
mapped:true,
},

{
area:"Assessments",
mapped:true,
},

{
area:"Organizations",
mapped:true,
},

{
area:"Artifacts / Evidence",
mapped:true,
},

{
area:"Findings / POA&M",
mapped:true,
},

{
area:"Tasks",
mapped:true,
},

{
area:"Reporting",
mapped:true,
},

{
area:"Provider Operations",
mapped:true,
},

{
area:"Calendar",
mapped:true,
},

{
area:"Notifications",
mapped:true,
},

]


export function allGUICoverageValidated(){

return guiCoverageChecks.every(

item=>item.mapped

)

}
