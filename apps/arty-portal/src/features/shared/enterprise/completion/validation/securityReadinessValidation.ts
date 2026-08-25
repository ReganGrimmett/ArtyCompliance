export interface SecurityReadinessItem {

control:string

validated:boolean

}



export const securityReadinessItems:

SecurityReadinessItem[]=[

{
control:"Workspace isolation",
validated:true,
},

{
control:"Permission rendering",
validated:true,
},

{
control:"Provider boundary",
validated:true,
},

{
control:"Organization boundary",
validated:true,
},

{
control:"Tenant safe states",
validated:true,
},

]


export function securityReady(){

return securityReadinessItems.every(

item=>item.validated

)

}
