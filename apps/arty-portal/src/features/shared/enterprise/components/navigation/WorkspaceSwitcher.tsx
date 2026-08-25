import {
Button,
Stack,
Typography,
} from "@mui/material"

import {
workspaceSwitchTargets,
} from "../../models/workspaceContextModel"


export default function WorkspaceSwitcher(){

return (

<Stack spacing={1}>

<Typography
sx={{
fontWeight:700,
}}
>

Workspace

</Typography>


{
workspaceSwitchTargets.map(
workspace=>(

<Button
key={workspace.id}
variant="outlined"
size="small"
>

{workspace.name}

</Button>

)
)
}

</Stack>

)

}
