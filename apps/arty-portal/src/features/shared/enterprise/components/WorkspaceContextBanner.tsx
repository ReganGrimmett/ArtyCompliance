import {
Paper,
Stack,
Typography,
} from "@mui/material"

import {
useWorkspaceBoundary,
} from "../hooks/useWorkspaceBoundary"


export default function WorkspaceContextBanner(){

const {
hasWorkspace,
workspaceType,
tenantId,
workspaceId,
}=useWorkspaceBoundary()


return (

<Paper
variant="outlined"
sx={{
padding:2,
}}
>

<Stack spacing={0.5}>

<Typography
variant="subtitle2"
>
Current Workspace
</Typography>


<Typography
variant="body2"
color="text.secondary"
>

{
hasWorkspace
?
`${workspaceType} workspace ${workspaceId}`
:
"No workspace selected"
}

</Typography>


{
hasWorkspace &&

<Typography
variant="caption"
color="text.secondary"
>

Tenant:
{tenantId}

</Typography>

}

</Stack>

</Paper>

)

}
