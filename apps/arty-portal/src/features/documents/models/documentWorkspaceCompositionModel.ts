export interface DocumentWorkspaceSections {

overview:boolean

editor:boolean

relationships:boolean

governance:boolean

history:boolean

}


export function isCompleteWorkspace(
value:DocumentWorkspaceSections
){

return Object.values(value)
.every(Boolean)

}
