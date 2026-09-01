import {
 Button,
 Stack,
} from "@mui/material"

import WorkspaceActionGuard from "../../../shared/enterprise/components/WorkspaceActionGuard"


export default function OrganizationSelfServiceActions(){

return (

<Stack
 direction="row"
 spacing={1}
>

<WorkspaceActionGuard
 capability="canManageAdmin"
>
<Button
 variant="contained"
>
Manage Roles
</Button>
</WorkspaceActionGuard>


<WorkspaceActionGuard
 capability="canManageArtifacts"
>
<Button
 variant="outlined"
>
Submit Evidence
</Button>
</WorkspaceActionGuard>


<WorkspaceActionGuard
 capability="canManageTasks"
>
<Button
 variant="outlined"
>
Manage Tasks
</Button>
</WorkspaceActionGuard>


</Stack>

)

}
