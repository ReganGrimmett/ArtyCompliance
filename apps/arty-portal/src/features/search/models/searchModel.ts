export type SearchCategory =
"Organizations"
|
"Assessments"
|
"Documents"
|
"Evidence"
|
"Artifacts"
|
"Findings"
|
"POAM"
|
"Frameworks"


export interface SearchResult {

id:string

title:string

category:SearchCategory

}


export const searchCategories:SearchCategory[]=[

"Organizations",

"Assessments",

"Documents",

"Evidence",

"Artifacts",

"Findings",

"POAM",

"Frameworks"

]
