import {
createWorkspaceObject,
} from "../../shared/enterprise/models/domainWorkspaceAdapters"


export function poamWorkspaceObjects(
items:{
id:string
title:string
status:string
owner:string
}[],
){

return items.map(
item =>
createWorkspaceObject(
item.id,
item.title,
item.status,
{
owner:item.owner,
},
),
)

}
