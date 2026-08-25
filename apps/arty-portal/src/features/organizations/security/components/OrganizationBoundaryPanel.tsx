import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import {

organizationBoundaryPreview,

organizationAccessGrantPreview,

} from "../models/organizationBoundaryModel"


export default function OrganizationBoundaryPanel(){

return (

<Stack spacing={2}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Workspace Security Boundary

</Typography>


<Typography>

Organization: {organizationBoundaryPreview.organizationName}

</Typography>


<Typography>

Isolation: {organizationBoundaryPreview.tenantIsolationStatus}

</Typography>


<Typography>

Scope: {organizationBoundaryPreview.dataScope}

</Typography>


</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Access Grants

</Typography>


{
organizationAccessGrantPreview.map(
grant=>(

<Typography
key={grant.id}
>

{grant.provider}: {grant.permission} ({grant.status})

</Typography>

)
)

}


</CardContent>

</Card>


</Stack>

)

}
