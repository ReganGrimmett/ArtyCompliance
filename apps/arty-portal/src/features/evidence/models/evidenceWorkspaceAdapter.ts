import {
createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function evidenceWorkspaceObjects(
items:{
id:string
name:string
status:string
health?:string
}[],
){

return items.map(
item =>
createWorkspaceObject(
item.id,
item.name,
item.status,
{
health:item.health ?? "Unknown",
},
),
)

}
