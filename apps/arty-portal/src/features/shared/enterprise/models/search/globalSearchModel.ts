export type SearchScope =

"workspace"
|
"assessment"
|
"organization"
|
"document"
|
"evidence"



export interface GlobalSearchResult {

id:string

title:string

type:string

scope:SearchScope

}



export const globalSearchPreview:

GlobalSearchResult[]=[

{
id:"result-001",
title:"CMMC Assessment",
type:"Assessment",
scope:"assessment",
},

{
id:"result-002",
title:"System Security Plan",
type:"Document",
scope:"document",
},

{
id:"result-003",
title:"Access Control Evidence",
type:"Evidence",
scope:"evidence",
},

]
