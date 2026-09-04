import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


import {
  artifactRelationshipPreview,
} from "../../models/artifactRelationshipModel"



export default function ArtifactRelationshipPanel(){

return (

<Stack spacing={2}>


<Typography
variant="h6"
sx={{
fontWeight:700,
}}
>
Compliance Relationships
</Typography>


<Typography
color="text.secondary"
>
Frameworks, controls, objectives, and assessment usage connected to this artifact.
</Typography>



{
artifactRelationshipPreview.map(
relationship => (

<Card
key={relationship.id}
variant="outlined"
>

<CardContent>

<Stack spacing={1}>


<Typography
variant="subtitle1"
sx={{
fontWeight:600,
}}
>
{relationship.relationshipType}
</Typography>


{
relationship.framework &&
<Typography>
Framework: {relationship.framework}
</Typography>
}


{
relationship.controlId &&
<Typography>
Control: {relationship.controlId}
</Typography>
}


{
relationship.objectiveId &&
<Typography>
Objective: {relationship.objectiveId}
</Typography>
}


<Chip
label={relationship.status}
/>


</Stack>

</CardContent>

</Card>

)
)

}


</Stack>

)

}

