import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
managedOrganizationPreview,
providerResourcePreview,
providerMetricPreview,
} from "../../models/providerOperationsWorkspaceModel"


export default function ProviderOperationsWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Provider Operations"

description="Manage provider operations, relationships, resources, and delivery metrics."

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
providerMetricPreview.map(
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



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Managed Organizations

</Typography>


{
managedOrganizationPreview.map(
organization=>(

<Typography
key={organization.id}
>

{organization.name}
|
{organization.relationshipStatus}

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

Provider Resources

</Typography>


{
providerResourcePreview.map(
resource=>(

<Typography
key={resource.id}
>

{resource.name}
|
{resource.role}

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
