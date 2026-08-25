import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
findingWorkspacePreview,
} from "../../models/findingWorkspaceModel"


export default function FindingPortfolioWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Findings"

description="Manage findings, risk, ownership, and remediation activities."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
findingWorkspacePreview.map(
finding=>({

id:finding.id,

name:finding.title,

status:finding.status,

})
)
}

columns={[

{
field:"name",
label:"Finding",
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
