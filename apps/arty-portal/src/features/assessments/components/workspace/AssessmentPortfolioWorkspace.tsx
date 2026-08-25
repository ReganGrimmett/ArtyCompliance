import {
Stack,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"


import {
assessmentExperiencePreview,
} from "../../models/assessmentExperienceModel"


export default function AssessmentPortfolioWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessments"

description="Manage assessment lifecycle, readiness, execution, QA, and closure."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
assessmentExperiencePreview.map(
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
