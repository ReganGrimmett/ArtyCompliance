export interface SSPSection {

 id:string

 title:string

 order:number

 completion:number

}


export function isSectionComplete(
 section:SSPSection
){

 return section.completion === 100

}
