import {
  Box,
  Card,
  CardContent,
  Divider,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from "@mui/material"

import type {
  ArtifactDefinitionCreationDraft,
} from "../../../models/artifactDefinitionCreationWizardModel"


type Props = {

  values:ArtifactDefinitionCreationDraft

  onChange:(value:ArtifactDefinitionCreationDraft)=>void

}


export default function ArtifactBasicDetailsStep(
{
values,
onChange,
}:Props
){

const updateIdentity = (
key:"name"|"description"|"artifactType"|"owner",
value:string,
) => {

  onChange({

    ...values,

    identity:{

      ...values.identity,

      [key]:value,

    },

  })

}


const updateCollectionMode = (
value:"manual"|"automatic",
) => {

  onChange({

    ...values,

    collection:{

      ...values.collection,

      mode:value,

    },

  })

}


return (

<Stack
spacing={3}
>


<Card
sx={{
borderRadius:3,
}}
>

<CardContent>

<Stack spacing={3}>

<Box>

<Typography
variant="h6"
sx={{fontWeight:700}}
>
Basic Information
</Typography>

<Typography
variant="body2"
color="text.secondary"
>
Define the artifact identity and ownership details.
</Typography>

</Box>


<Divider />


<TextField
label="Artifact Name"
fullWidth
value={values.identity.name}
onChange={
e =>
updateIdentity(
"name",
e.target.value,
)
}
/>


<TextField
label="Artifact Type"
select
fullWidth
value={values.identity.artifactType}
onChange={
e =>
updateIdentity(
"artifactType",
e.target.value,
)
}
>

<MenuItem value="Document">
Document
</MenuItem>

<MenuItem value="Configuration Baseline">
Configuration Baseline
</MenuItem>

<MenuItem value="Diagram">
Diagram
</MenuItem>

<MenuItem value="Evidence Package">
Evidence Package
</MenuItem>

</TextField>


<TextField
label="Owner / Responsible Party"
fullWidth
value={values.identity.owner ?? ""}
onChange={
e =>
updateIdentity(
"owner",
e.target.value,
)
}
/>


<TextField
label="Description"
fullWidth
multiline
minRows={5}
value={values.identity.description}
onChange={
e =>
updateIdentity(
"description",
e.target.value,
)
}
/>


</Stack>

</CardContent>

</Card>



<Card
sx={{
borderRadius:3,
}}
>

<CardContent>

<Stack spacing={2}>

<Typography
variant="h6"
sx={{fontWeight:700}}
>
Collection Configuration
</Typography>


<Typography
variant="body2"
color="text.secondary"
>
Select how evidence will be collected.
</Typography>


<TextField
label="Collection Method"
select
fullWidth
value={values.collection.mode}
onChange={
e =>
updateCollectionMode(
e.target.value as "manual"|"automatic",
)
}
>

<MenuItem value="manual">
Manual Collection
</MenuItem>


<MenuItem value="automatic">
Automated Collection
</MenuItem>


</TextField>


</Stack>

</CardContent>

</Card>


</Stack>

)

}

