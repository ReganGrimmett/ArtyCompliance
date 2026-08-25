import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

reportingAnalyticsPreview,

assessmentAnalyticsPreview,

} from "../models/reportingAnalyticsModel"



export default function ReportingAnalyticsWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Reporting & Analytics"

description="Analyze compliance posture, assessments, evidence health, and operational performance."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Analytics Metrics

</Typography>


{
reportingAnalyticsPreview.map(
metric=>(

<Typography
key={metric.id}
>

{metric.label}
:
{metric.value}
|
{metric.scope}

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

Assessment Analytics

</Typography>


{
assessmentAnalyticsPreview.map(
metric=>(

<Typography
key={metric.label}
>

{metric.label}: {metric.value}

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
