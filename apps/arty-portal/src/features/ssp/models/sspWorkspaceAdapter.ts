import {
createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function sspWorkspaceObjects(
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
