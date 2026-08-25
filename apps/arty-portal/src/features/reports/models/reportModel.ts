export interface ReportDefinition {

id:string

name:string

category:string

roles:string[]

}


export const reports:ReportDefinition[]=[

{
id:"assessment-summary",
name:"Assessment Summary",
category:"Assessment",
roles:["Provider","Organization"]
},

{
id:"evidence-health",
name:"Evidence Health",
category:"Evidence",
roles:["Provider","Organization"]
},

{
id:"finding-remediation",
name:"Finding Remediation",
category:"Findings",
roles:["Provider","Organization"]
}

]
