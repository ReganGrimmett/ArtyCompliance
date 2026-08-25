export interface SSPStatement {

id:string

sectionId:string

requirementId:string

objectiveId:string

content:string

owner:string

}


export function hasStatement(
statement:SSPStatement
){

return statement.content.length > 0

}
