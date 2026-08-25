import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
organizationWorkspacePreview,
organizationContactsPreview,
serviceAgreementPreview,
} from "../../models/organizationWorkspaceModel"


export default function OrganizationWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Organizations"

description="Manage organization relationships, profiles, contacts, and services."

>

<Stack spacing={2.5}>


{
organizationWorkspacePreview.map(
organization=>(

<Card
key={organization.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{organization.name}

</Typography>


<Typography>

Industry: {organization.industry}

</Typography>


<Typography>

Assessments: {organization.assessments}

</Typography>


<Typography>

Relationship: {organization.relationshipStatus}

</Typography>


</CardContent>

</Card>

)
)

}



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Contacts

</Typography>


{
organizationContactsPreview.map(
contact=>(

<Typography
key={contact.id}
>

{contact.name}: {contact.role}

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
serviceAgreementPreview.map(
agreement=>(

<Typography
key={agreement.id}
>

{agreement.name}: {agreement.status}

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
