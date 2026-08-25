import {
createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function findingWorkspaceObjects(
items:{
id:string
title:string
severity:string
status:string
}[],
){

return items.map(
item =>
createWorkspaceObject(
item.id,
item.title,
item.status,
{
severity:item.severity,
},
),
)

}
