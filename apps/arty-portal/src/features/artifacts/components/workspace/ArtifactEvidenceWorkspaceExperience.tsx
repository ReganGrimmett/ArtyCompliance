import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

artifactWorkspacePreview,

evidenceHealthPreview,

} from "../../models/artifactEvidenceWorkspaceModel"


export default function ArtifactEvidenceWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Artifacts / Evidence"

description="Manage evidence artifacts, relationships, ownership, and readiness."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Evidence Health

</Typography>


{
evidenceHealthPreview.map(
item=>(

<Typography
key={item.label}
>

{item.label}: {item.value}

</Typography>

)
)

}

</CardContent>

</Card>



{
artifactWorkspacePreview.map(
artifact=>(

<Card
key={artifact.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{artifact.name}

</Typography>


<Typography>

Type: {artifact.type}

</Typography>


<Typography>

Ownership: {artifact.ownership}

</Typography>


<Typography>

State: {artifact.state}

</Typography>


<Typography>

Relationships: {artifact.relationships}

</Typography>


</CardContent>

</Card>

)
)

}


</Stack>

</EnterpriseWorkspaceLayout>

)

}
