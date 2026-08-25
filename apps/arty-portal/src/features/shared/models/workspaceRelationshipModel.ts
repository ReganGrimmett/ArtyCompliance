export interface WorkspaceRelationships {

frameworks:string[]

requirements:string[]

objectives:string[]

documents:string[]

artifacts:string[]

evidence:string[]

assessments:string[]

findings:string[]

poams:string[]

}


export function relationshipCount(
value:WorkspaceRelationships
){

return Object.values(value)
.reduce(
(total,item)=>total+item.length,
0
)

}
