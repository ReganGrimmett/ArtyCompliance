import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
automationActivityPreview,
} from "../../models/automationWorkspaceModel"


export default function AutomationWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Automation"

description="Manage workflow automation activity and operational events."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
automationActivityPreview.map(
activity=>({

id:activity.id,

name:activity.name,

status:activity.status,

})
)
}

columns={[

{
field:"name",
label:"Automation",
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
