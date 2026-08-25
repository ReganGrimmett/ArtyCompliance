import {
createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function frameworkWorkspaceObjects(
items:{
id:string
name:string
status:string
}[],
){

return items.map(
item =>
createWorkspaceObject(
item.id,
item.name,
item.status,
),
)

}
