import {
Button,
Menu,
MenuItem,
} from "@mui/material"

import {
useState,
} from "react"

import {
defaultWorkspaceViews,
} from "../models/workspaceViewModel"


export default function WorkspaceViewMenu(){

const [
anchor,
setAnchor,
]=useState<HTMLElement|null>(null)


return (

<>

<Button
variant="outlined"
onClick={
event=>setAnchor(event.currentTarget)
}
>
Views
</Button>


<Menu

anchorEl={anchor}

open={Boolean(anchor)}

onClose={
()=>setAnchor(null)
}

>

{
defaultWorkspaceViews.map(
view=>(

<MenuItem
key={view.id}
>
{view.label}
</MenuItem>

)
)

}

</Menu>

</>

)

}
