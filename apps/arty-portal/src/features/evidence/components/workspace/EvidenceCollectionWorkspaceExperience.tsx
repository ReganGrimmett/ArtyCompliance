import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
evidenceRelationshipPreview,
evidenceRequestPreview,
evidenceReadinessPreview,
} from "../../models/evidenceCollectionWorkspaceModel"


export default function EvidenceCollectionWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Evidence Collection"

description="Manage evidence requests, relationships, reviews, and readiness."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Readiness

</Typography>


{
evidenceReadinessPreview.map(
item=>(

<Typography
key={item.metric}
>

{item.metric}: {item.value}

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

Evidence Requests

</Typography>


{
evidenceRequestPreview.map(
request=>(

<Typography
key={request.id}
>

{request.title}: {request.state}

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

Artifact Relationships

</Typography>


{
evidenceRelationshipPreview.map(
relationship=>(

<Typography
key={relationship.id}
>

{relationship.artifact}
{" -> "}
{relationship.requirement}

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
