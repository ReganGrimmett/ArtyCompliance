import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
taskWorkspacePreview,
} from "../../models/taskWorkspaceModel"


export default function TaskWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Tasks / My Work"

description="Manage assigned work, activities, deadlines, and workflow progress."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
taskWorkspacePreview.map(
task=>({

id:task.id,

name:task.title,

status:task.status,

})
)
}

columns={[

{
field:"name",
label:"Task",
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
