export interface DocumentLibraryState {

search:string

status?:string

owner?:string

framework?:string

assessment?:string

}


export function hasDocumentFilter(
state:DocumentLibraryState
){

return Boolean(
state.search ||
state.status ||
state.owner ||
state.framework ||
state.assessment
)

}
