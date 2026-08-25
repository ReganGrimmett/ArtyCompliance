export interface SavedView {

id:string

name:string

filters:Record<string,string>

columns:string[]

}


export function isValidSavedView(
view:SavedView
){

return (
view.name.length > 0 &&
view.columns.length > 0
)

}
