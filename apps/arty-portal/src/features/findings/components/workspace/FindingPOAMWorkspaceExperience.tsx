import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
findingWorkspacePreview,
poamMilestonePreview,
findingRiskSummaryPreview,
} from "../../models/findingWorkspaceModel"


export default function FindingPOAMWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Findings / POA&M"

description="Manage findings, remediation plans, risk, and milestones."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Risk Summary

</Typography>


{
findingRiskSummaryPreview.map(
item=>(

<Typography
key={item.label}
>

{item.label}: {item.value}

</Typography>

)
)

}

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Findings

</Typography>


{
findingWorkspacePreview.map(
finding=>(

<Typography
key={finding.id}
>

{finding.title}
|
{finding.severity}
|
{finding.status}

</Typography>

)
)

}

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

POA&M Milestones

</Typography>


{
poamMilestonePreview.map(
milestone=>(

<Typography
key={milestone.id}
>

{milestone.milestone}
|
{milestone.status}

</Typography>

)
)

}

</CardContent>

</Card>


</Stack>

</EnterpriseWorkspaceLayout>

)

}
