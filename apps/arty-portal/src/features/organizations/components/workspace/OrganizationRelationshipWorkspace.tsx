import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
organizationRelationshipPreview,
} from "../../models/organizationWorkspaceModel"


export default function OrganizationRelationshipWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Organizations"

description="Manage organization relationships and authorized workspace access."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
organizationRelationshipPreview.map(
organization=>({

id:organization.id,

name:organization.name,

status:organization.status,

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
