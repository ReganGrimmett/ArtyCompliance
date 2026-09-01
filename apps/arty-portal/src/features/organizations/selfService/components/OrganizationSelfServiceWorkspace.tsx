import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import OrganizationSelfServiceActions from "./OrganizationSelfServiceActions"


import {

organizationRoleAssignments,

evidenceSubmissionPreview,

organizationTaskOwnershipPreview,

organizationAuditPreview,

} from "../models/organizationSelfServiceModel"



export default function OrganizationSelfServiceWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Organization Self-Service"

description="Manage organization users, evidence submissions, tasks, and audit activity."

>

<Stack spacing={2.5}>

<OrganizationSelfServiceActions />

<OrganizationSelfServiceActions />


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Roles

</Typography>


{
organizationRoleAssignments.map(
item=>(

<Typography
key={item.id}
>

{item.user}
|
{item.role}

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

Evidence Submissions

</Typography>


{
evidenceSubmissionPreview.map(
item=>(

<Typography
key={item.id}
>

{item.title}
|
{item.status}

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

Task Ownership

</Typography>


{
organizationTaskOwnershipPreview.map(
item=>(

<Typography
key={item.id}
>

{item.task}
|
{item.owner}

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

Audit Activity

</Typography>


{
organizationAuditPreview.map(
item=>(

<Typography
key={item.id}
>

{item.action}
|
{item.actor}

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
