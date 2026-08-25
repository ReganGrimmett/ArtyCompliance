export interface SSPSection {

id:string

name:string

completed:boolean

}


export function completedSections(
sections:SSPSection[]
){

return sections.filter(
section=>section.completed
).length

}
