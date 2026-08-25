export interface NavigationPermission {

route:string

label:string

requiredScope:string

}


export const enterpriseNavigationPermissions:

NavigationPermission[]=[

{
route:"/dashboard",
label:"Dashboard",
requiredScope:"View",
},

{
route:"/assessments",
label:"Assessments",
requiredScope:"View",
},

{
route:"/organizations",
label:"Organizations",
requiredScope:"Provider",
},

{
route:"/provider-operations",
label:"Provider Operations",
requiredScope:"Provider",
},

{
route:"/reports",
label:"Reporting",
requiredScope:"View",
},

]
