export interface SSPSection {

id:string

title:string

completion:number

owner?:string

status:
| "Draft"
| "Review"
| "Approved"
| "Published"

}


export function sectionComplete(
section:SSPSection
){

return section.completion === 100

}
