import {
 Button,
 Stack,
} from "@mui/material"

import WorkspaceActionGuard from "../../../shared/enterprise/components/WorkspaceActionGuard"


export default function ProviderRelationshipActions(){

return (

<Stack
 direction="row"
 spacing={1}
>

<WorkspaceActionGuard
 capability="canAccessProviderOperations"
>
<Button
 variant="contained"
>
Create Relationship
</Button>
</WorkspaceActionGuard>


<WorkspaceActionGuard
 capability="canManageOrganizations"
>
<Button
 variant="outlined"
>
Manage Access
</Button>
</WorkspaceActionGuard>


<WorkspaceActionGuard
 capability="canManageServiceAgreements"
>
<Button
 variant="outlined"
>
Manage Service Agreements
</Button>
</WorkspaceActionGuard>


</Stack>

)

}



