import {
Card,
CardContent,
Chip,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

assessmentObjectivePreview,

calculateRequirementAnalytics,

} from "../models/assessmentRequirementIntelligenceModel"



export default function AssessmentRequirementIntelligenceWorkspace(){

const analytics=
calculateRequirementAnalytics(
assessmentObjectivePreview
)


return (

<EnterpriseWorkspaceLayout

title="Requirement Intelligence"

description="Analyze requirement readiness, objectives, evidence coverage, and findings."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Requirement Readiness

</Typography>


<Typography>

Total Objectives: {analytics.total}

</Typography>


<Typography>

Ready: {analytics.ready}

</Typography>


<Typography>

Needs Attention: {analytics.attention}

</Typography>


</CardContent>

</Card>



{
assessmentObjectivePreview.map(
objective=>(

<Card
key={objective.id}
variant="outlined"
>

<CardContent>

<Stack spacing={1}>


<Typography
sx={{
fontWeight:700,
}}
>

{objective.domain}

</Typography>


<Typography>

{objective.control}
|
{objective.requirement}

</Typography>


<Typography>

{objective.objective}

</Typography>


<Chip

label={objective.status}

/>


<Typography>

Evidence: {objective.evidence}
|
Findings: {objective.findings}

</Typography>


</Stack>

</CardContent>

</Card>

)
)

}


</Stack>

</EnterpriseWorkspaceLayout>

)

}
