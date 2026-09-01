import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import ProviderAdministrationActions from "./ProviderAdministrationActions"


import {

providerUserPreview,

providerAccessGrantPreview,

providerAuditPreview,

} from "../models/providerAdministrationModel"



export default function ProviderAdministrationWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Provider Administration"

description="Manage provider users, access grants, and operational controls."

>

<Stack spacing={2.5}>

<ProviderAdministrationActions />


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Provider Users

</Typography>


{
providerUserPreview.map(
user=>(

<Typography
key={user.id}
>

{user.name}
|
{user.role}
|
{user.status}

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

Organization Access Grants

</Typography>


{
providerAccessGrantPreview.map(
grant=>(

<Typography
key={grant.id}
>

{grant.organization}
|
{grant.access}
|
{grant.status}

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

Audit History

</Typography>


{
providerAuditPreview.map(
event=>(

<Typography
key={event.id}
>

{event.action}
|
{event.actor}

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
