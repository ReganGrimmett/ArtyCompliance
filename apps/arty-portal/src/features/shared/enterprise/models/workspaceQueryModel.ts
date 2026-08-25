import type {
WorkspaceObject,
} from "./domainWorkspaceAdapters"


export function filterWorkspaceObjects(
objects:WorkspaceObject[],
search:string,
){

if(!search.trim()){

return objects

}

const value=search.toLowerCase()

return objects.filter(
object =>
object.name
.toLowerCase()
.includes(value)
||
object.status
.toLowerCase()
.includes(value),
)

}


export function selectedWorkspaceObject(
objects:WorkspaceObject[],
id?:string,
){

if(!id){

return undefined

}

return objects.find(
object =>
object.id===id,
)

}
