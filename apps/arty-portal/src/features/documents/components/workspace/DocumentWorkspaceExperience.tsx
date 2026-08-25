import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
documentWorkspacePreview,
} from "../../models/documentWorkspaceModel"


export default function DocumentWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Documents"

description="Manage governed documents, versions, ownership, and approvals."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
documentWorkspacePreview.map(
document=>({

id:document.id ?? document.documentId ?? "unknown",

name:document.name,

status:document.status,

})
)
}

columns={[

{
field:"name",
label:"Document",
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
