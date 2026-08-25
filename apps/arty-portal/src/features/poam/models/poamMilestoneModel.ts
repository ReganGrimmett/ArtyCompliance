export interface POAMMilestone {

 id:string

 name:string

 dueDate:string

 completion:number

}


export function milestoneComplete(
 milestone:POAMMilestone
){

 return milestone.completion === 100

}
