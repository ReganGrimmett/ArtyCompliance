import {
 Stack,
 Button,
} from "@mui/material"

import WorkspaceActionGuard from "../../../shared/enterprise/components/WorkspaceActionGuard"


export default function FrameworkManagementActions(){

return (

<Stack direction="row" spacing={1}>

<WorkspaceActionGuard
    capability="canManageFrameworks"
>
<Button
    variant="contained"
>
Create Framework
</Button>
</WorkspaceActionGuard>


<WorkspaceActionGuard
    capability="canManageFrameworks"
>
<Button
    variant="outlined"
>
Import Framework
</Button>
</WorkspaceActionGuard>


</Stack>

)

}
