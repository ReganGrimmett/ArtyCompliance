import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

organizationDashboardMetrics,

organizationUsersPreview,

organizationSettingsPreview,

} from "../models/organizationDashboardModel"



export default function OrganizationDashboardExperience(){

return (

<EnterpriseWorkspaceLayout

title="Organization Dashboard"

description="Manage organization compliance posture, users, settings, and operational visibility."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Organization Metrics

</Typography>


{
organizationDashboardMetrics.map(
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

Organization Users

</Typography>


{
organizationUsersPreview.map(
user=>(

<Typography
key={user.id}
>

{user.name}
|
{user.role}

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

Settings

</Typography>


{
organizationSettingsPreview.map(
setting=>(

<Typography
key={setting.label}
>

{setting.label}: {setting.value}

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
