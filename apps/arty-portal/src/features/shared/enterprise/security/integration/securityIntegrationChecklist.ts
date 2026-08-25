export interface SecurityIntegrationCheck {

area:string

validated:boolean

}



export const securityIntegrationChecklist:

SecurityIntegrationCheck[]=[

{
area:"Provider workspace isolation",
validated:false,
},

{
area:"Organization workspace isolation",
validated:false,
},

{
area:"Permission-aware rendering",
validated:false,
},

{
area:"Navigation security filtering",
validated:false,
},

{
area:"Sensitive error state protection",
validated:false,
},

]



export function getSecurityIntegrationStatus(){

return securityIntegrationChecklist.every(

item=>item.validated

)

}
