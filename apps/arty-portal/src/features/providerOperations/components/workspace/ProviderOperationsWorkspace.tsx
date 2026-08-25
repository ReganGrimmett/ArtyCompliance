import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
providerOperationsPreview,
} from "../../models/providerOperationsWorkspaceModel"


export default function ProviderOperationsWorkspace(){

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
