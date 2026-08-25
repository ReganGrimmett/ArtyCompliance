export interface SSPSection {

 id:string

 title:string

 order:number

 completion:number

 status:
  | "Draft"
  | "Review"
  | "Approved"
  | "Published"
  | "Archived"

}


export function isSSPSectionComplete(
 section:SSPSection,
){

 return section.completion === 100

}
