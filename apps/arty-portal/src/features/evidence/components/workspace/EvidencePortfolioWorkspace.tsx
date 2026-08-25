import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
evidencePortfolioPreview,
} from "../../models/evidencePortfolioModel"


export default function EvidencePortfolioWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Evidence"

description="Manage evidence records, ownership, validation, and assessment relationships."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
evidencePortfolioPreview.map(
item=>({

id:item.id,

name:item.name,

status:item.status,

})
)
}

columns={[

{
field:"name",
label:"Evidence",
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
