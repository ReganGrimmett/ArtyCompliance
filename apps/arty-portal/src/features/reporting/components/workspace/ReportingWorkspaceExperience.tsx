import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import {
reportingMetricsPreview,
assessmentTrendPreview,
} from "../../models/reportingWorkspaceModel"


export default function ReportingWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Reporting & Analytics"

description="Analyze compliance posture, assessment performance, and operational health."

>

<Stack spacing={2.5}>


<Stack
direction="row"
spacing={2}
sx={{
flexWrap:"wrap",
}}
>

{
reportingMetricsPreview.map(
metric=>(

<Card
key={metric.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{metric.label}

</Typography>


<Typography
variant="h5"
>

{metric.value}

</Typography>


<Typography
color="text.secondary"
>

{metric.scope}

</Typography>

</CardContent>

</Card>

)
)
}

</Stack>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Assessment Trends

</Typography>


{
assessmentTrendPreview.map(
trend=>(

<Typography
key={trend.period}
>

{trend.period}: {trend.value}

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
