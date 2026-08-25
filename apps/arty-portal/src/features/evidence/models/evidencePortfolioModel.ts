export interface EvidencePortfolioItem {

id:string

name:string

owner:string

source:string

status:string

version:string

}

export const evidencePortfolioPreview:

EvidencePortfolioItem[]=[

{
id:"evidence-001",
name:"Access Control Policy",
owner:"Organization",
source:"Uploaded",
status:"Validated",
version:"v3",
},

{
id:"evidence-002",
name:"Security Configuration Baseline",
owner:"Provider",
source:"Managed Artifact",
status:"Available",
version:"v5",
},

]
