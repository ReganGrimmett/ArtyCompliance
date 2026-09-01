import {
Stack,
Typography,
} from "@mui/material"

import { useWorkspaceCapabilities } from "../../../shared/enterprise/hooks/useWorkspaceCapabilities"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
providerOperationsPreview,
} from "../../models/providerOperationsWorkspaceModel"


export default function ProviderOperationsWorkspace(){

const { can } = useWorkspaceCapabilities()

if(!can("canAccessProviderOperations")){

return (

<EnterpriseWorkspaceLayout

title="Provider Operations"

description="Provider Operations is only available to provider accounts."

>

<Stack spacing={2}>

<Typography>

You do not have access to this workspace.

</Typography>

</Stack>

</EnterpriseWorkspaceLayout>

)

}

return (

<EnterpriseWorkspaceLayout

title="Provider Operations"

description="Manage provider services, organization relationships, and operational assignments."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
providerOperationsPreview.map(
operation=>({

id:operation.id,

name:operation.organization?.name ?? operation.name,

status:operation.status,

})
)
}

columns={[

{
field:"name",
label:"Organization",
},

{
field:"status",
label:"Status",
},

]}

onSelect={()=>{}}

/>

</Stack>

</EnterpriseWorkspaceLayout>

)

}
