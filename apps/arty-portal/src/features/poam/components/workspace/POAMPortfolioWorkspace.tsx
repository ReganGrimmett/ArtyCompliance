import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
poamWorkspacePreview,
} from "../../models/poamWorkspaceModel"


export default function POAMPortfolioWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="POA&M"

description="Track remediation plans, milestones, and completion status."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
poamWorkspacePreview.map(
item=>({

id:item.id,

name:item.finding,

status:item.status,

})
)
}

columns={[

{
field:"name",
label:"Remediation Item",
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
