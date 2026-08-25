export interface SSPStatement {

id:string

requirement:string

objective:string

statement:string

owner:string

}


export function hasImplementationStatement(
statement:SSPStatement
){

return statement.statement.length > 0

}
