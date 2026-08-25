import {
Button,
Menu,
MenuItem,
} from "@mui/material"

import {
useState,
} from "react"

import {
useWorkspaceSwitch,
} from "../hooks/useWorkspaceSwitch"


const workspaceTargets=[

{
id:"org-001",
name:"Acme Defense",
type:"Organization" as const,
},

{
id:"org-002",
name:"Beta Aerospace",
type:"Organization" as const,
},

]


export default function WorkspaceSwitcher(){

const {
currentWorkspace,
switchWorkspace,
}=useWorkspaceSwitch()


const [
anchor,
setAnchor,
]=useState<HTMLElement|null>(null)


return (

<>

<Button
onClick={
event=>setAnchor(event.currentTarget)
}
>

{
currentWorkspace?.displayName
||
"Select Workspace"
}

</Button>


<Menu

anchorEl={anchor}

open={Boolean(anchor)}

onClose={
()=>setAnchor(null)
}

>

{
workspaceTargets.map(
workspace=>(

<MenuItem

key={workspace.id}

onClick={()=>{

switchWorkspace(workspace)

setAnchor(null)

}}

>

{workspace.name}

</MenuItem>

)
)

}

</Menu>

</>

)

}
