import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"

import ProviderRelationshipActions from "./ProviderRelationshipActions"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

providerRelationshipPreview,

serviceAgreementWorkspacePreview,

relationshipAuditPreview,

} from "../models/providerRelationshipWorkspaceModel"


export default function ProviderRelationshipWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Provider Relationships"

description="Manage organization relationships, service agreements, and access boundaries."

>

<Stack spacing={2.5}>

<ProviderRelationshipActions />


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Organization Relationships

</Typography>


{
providerRelationshipPreview.map(
relationship=>(

<Typography
key={relationship.id}
>

{relationship.organization}
|
{relationship.status}
|
{relationship.accessLevel}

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
serviceAgreementWorkspacePreview.map(
agreement=>(

<Typography
key={agreement.id}
>

{agreement.organization}
:
{agreement.name}
|
{agreement.status}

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

Relationship Audit

</Typography>


{
relationshipAuditPreview.map(
entry=>(

<Typography
key={entry.id}
>

{entry.action}
|
{entry.actor}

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
