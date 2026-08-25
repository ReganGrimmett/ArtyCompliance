export interface SSPSection {

sectionId:string

sspId:string

title:string

content:string

order:number

}


export function isValidSSPSection(
section:SSPSection
){

return Boolean(
section.sectionId &&
section.title
)

}
