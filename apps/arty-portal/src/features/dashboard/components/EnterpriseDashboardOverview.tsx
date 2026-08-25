import {
    Card,
    CardContent,
    Chip,
    Stack,
    Typography,
} from "@mui/material"


import {
    dashboardMetricPreview,
} from "../models/enterpriseDashboardModel"


export default function EnterpriseDashboardOverview(){

return (

<Stack spacing={2.5}>

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>
Operational Dashboard
</Typography>


<Typography
color="text.secondary"
>
Enterprise compliance overview and workspace readiness.
</Typography>

</CardContent>

</Card>


<Card variant="outlined">

<CardContent>

<Stack spacing={2}>

{
dashboardMetricPreview.map(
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
{metric.title}
</Typography>


<Typography>
{metric.value}
</Typography>


<Typography
color="text.secondary"
>
{metric.description}
</Typography>


<Chip
size="small"
label={metric.status}
/>

</CardContent>

</Card>

),
)

}

</Stack>

</CardContent>

</Card>


</Stack>

)

}
