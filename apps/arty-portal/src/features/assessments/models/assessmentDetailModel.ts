export interface AssessmentDetailSection {

id:string

label:string

description:string

}


export const assessmentDetailSections:

AssessmentDetailSection[]=[

{
id:"overview",
label:"Overview",
description:"Assessment summary and status",
},

{
id:"requirements",
label:"Requirements",
description:"Controls, objectives, and requirement progress",
},

{
id:"evidence",
label:"Evidence",
description:"Evidence relationships and readiness",
},

{
id:"documents",
label:"Documents",
description:"Governed assessment documents",
},

{
id:"ssp",
label:"SSP",
description:"System Security Plan content",
},

{
id:"findings",
label:"Findings",
description:"Assessment findings and remediation",
},

{
id:"qa",
label:"QA",
description:"Quality review workflow",
},

{
id:"closure",
label:"Closure",
description:"Final assessment closure",
},

]
