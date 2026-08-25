import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"
import WorkspaceSummaryCards from "../../../shared/enterprise/components/WorkspaceSummaryCards"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
assessmentWorkspacePreview,
} from "../../models/assessmentWorkspaceModel"


export default function AssessmentWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Assessments"

description="Manage compliance assessments, preparation, execution, QA, and closure."

>

<Stack spacing={2.5}>


<WorkspaceSearchToolbar

search=""

onSearch={()=>{}}

/>


<WorkspaceSummaryCards

cards={[

{
label:"Active Assessments",
value:"2",
},

{
label:"Preparation",
value:"1",
},

{
label:"QA Review",
value:"1",
},

]}

/>


<InteractiveWorkspaceTable

rows={
assessmentWorkspacePreview.map(
assessment=>({

id:assessment.id,

name:assessment.name,

status:assessment.status,

})
)
}

columns={[

{
field:"name",
label:"Assessment",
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
