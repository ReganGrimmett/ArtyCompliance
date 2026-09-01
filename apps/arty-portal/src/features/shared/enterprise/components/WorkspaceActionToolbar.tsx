import {
Button,
Stack,
} from "@mui/material"

import {
evaluateWorkspaceAction,
} from "../models/workspaceActionModel"

import type {
WorkspaceAction,
} from "../models/workspaceActionModel"


export default function WorkspaceActionToolbar(
props?:{
actorType?:string
permissions?:("View"|"Edit"|"Manage")[]
capabilities?:Record<string,boolean>
}
){

const context = {
actorType: props?.actorType ?? "Organization",
permissions: props?.permissions ?? ["View"],
capabilities: props?.capabilities,
}

const actions:WorkspaceAction[]=[
{
id:"saved-view",
label:"Saved Views",
requiredPermission:"View",
},
{
id:"columns",
label:"Columns",
requiredPermission:"View",
},
{
id:"manage",
label:"Actions",
requiredPermission:"Manage",
providerOnly:true,
},
]


return (

<Stack
direction="row"
spacing={1}
>

{
actions
.filter(
action =>
evaluateWorkspaceAction(
action,
context,
).visible,
)
.map(
action =>
<Button
key={action.id}
variant={
action.requiredPermission === "Manage"
?
"contained"
:
"outlined"
}
size="small"
disabled={
!evaluateWorkspaceAction(
action,
context,
).enabled
}
>
{action.label}
</Button>
)

}

</Stack>

)

}
