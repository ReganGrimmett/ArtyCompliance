import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

providerDashboardMetrics,

providerResourceAssignments,

serviceAgreementWorkflows,

} from "../models/providerDashboardModel"



export default function ProviderDashboardExperience(){

return (

<EnterpriseWorkspaceLayout

title="Provider Dashboard"

description="Manage provider operations, resources, relationships, and delivery performance."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Provider Metrics

</Typography>


{
providerDashboardMetrics.map(
metric=>(

<Typography
key={metric.id}
>

{metric.label}: {metric.value}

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

Resource Assignments

</Typography>


{
providerResourceAssignments.map(
assignment=>(

<Typography
key={assignment.id}
>

{assignment.resource}
|
{assignment.role}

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

Service Agreements

</Typography>


{
serviceAgreementWorkflows.map(
agreement=>(

<Typography
key={agreement.id}
>

{agreement.organization}
|
{agreement.status}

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
