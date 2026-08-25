export interface ResponsiveBreakpoint {

name:string

minimumWidth:number

behavior:string

}


export const enterpriseResponsiveBreakpoints:

ResponsiveBreakpoint[]=[

{
name:"mobile",
minimumWidth:0,
behavior:"single column navigation drawer",
},

{
name:"tablet",
minimumWidth:768,
behavior:"persistent workspace navigation",
},

{
name:"desktop",
minimumWidth:1280,
behavior:"full enterprise workspace layout",
},

{
name:"large",
minimumWidth:1600,
behavior:"expanded multi-panel workspace",
},

]
