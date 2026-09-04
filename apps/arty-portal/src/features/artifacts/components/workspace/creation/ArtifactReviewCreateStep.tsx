import {
  Box,
  Divider,
  Typography,
} from "@mui/material"

import type {
  ArtifactDefinitionCreationDraft,
} from "../../../models/artifactDefinitionCreationWizardModel"


type Props = {

  values:ArtifactDefinitionCreationDraft

}


export default function ArtifactReviewCreateStep(
{
values,
}:Props
){


return (

<Box
sx={{
display:"grid",
gap:2,
}}
>


<Typography variant="h6">
Review Artifact Definition
</Typography>


<Typography>
Name: {values.identity.name || "Not provided"}
</Typography>


<Typography>
Type: {values.identity.artifactType || "Not provided"}
</Typography>


<Typography>
Description:
</Typography>


<Typography color="text.secondary">
{values.identity.description || "No description provided."}
</Typography>


<Divider />


<Typography variant="subtitle1">
Framework Mapping
</Typography>


<Typography>
Frameworks:
{
values.mappings.frameworks.length > 0
?
values.mappings.frameworks.join(", ")
:
"No frameworks selected."
}
</Typography>


<Typography>
Controls:
{
values.mappings.controls.length > 0
?
values.mappings.controls.join(", ")
:
"No controls selected."
}
</Typography>


<Divider />


<Typography variant="subtitle1">
Collection Configuration
</Typography>


<Typography>
Mode:
{
values.collection.mode === "automatic"
?
"Automatic"
:
"Manual"
}
</Typography>



{
values.collection.mode === "automatic" &&

<>

<Typography>
Target:
{
values.collection.automatic.target || "Not configured"
}
</Typography>


<Typography>
Playwright Instructions:
</Typography>


<Typography color="text.secondary">
{
values.collection.automatic.playwrightInstructions ||
"No Artimation instructions configured."
}
</Typography>


<Typography>
Validation Rules:
</Typography>


<Typography color="text.secondary">
{
values.collection.automatic.validationRules ||
"No validation rules configured."
}
</Typography>

</>

}



</Box>

)

}

