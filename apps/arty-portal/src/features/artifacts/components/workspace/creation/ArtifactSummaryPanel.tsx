import {
  Box,
  Card,
  CardContent,
  Divider,
  Typography,
} from "@mui/material"

import type {
  ArtifactDefinitionCreationDraft,
} from "../../../models/artifactDefinitionCreationWizardModel"


type Props = {

  values:ArtifactDefinitionCreationDraft

}


export default function ArtifactSummaryPanel(
{
values,
}:Props
){


return (

<Card variant="outlined">

<CardContent>


<Typography variant="h6">
Artifact Summary
</Typography>


<Box
sx={{
mt:2,
display:"grid",
gap:1,
}}
>


<Typography>
Name:
{" "}
{values.identity.name || "Not provided"}
</Typography>


<Typography>
Type:
{" "}
{values.identity.artifactType || "Not provided"}
</Typography>


<Typography>
Collection:
{" "}
{
values.collection.mode === "automatic"
?
"Automatic"
:
"Manual"
}
</Typography>


<Divider sx={{my:1}} />


<Typography variant="subtitle2">
Framework Mapping
</Typography>


<Typography>
Frameworks:
{" "}
{
values.mappings.frameworks.length
}
</Typography>


<Typography>
Controls:
{" "}
{
values.mappings.controls.length
}
</Typography>


<Typography>
Objectives:
{" "}
{
values.mappings.objectives.length
}
</Typography>


{
values.collection.mode === "automatic" &&

<>

<Divider sx={{my:1}} />


<Typography variant="subtitle2">
Artimation
</Typography>


<Typography>
Configured:
{" "}
{
values.collection.automatic.playwrightInstructions
?
"Yes"
:
"No"
}
</Typography>

</>

}


</Box>


</CardContent>

</Card>

)

}

