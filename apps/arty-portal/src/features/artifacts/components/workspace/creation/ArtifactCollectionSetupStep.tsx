import {
  Box,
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


export default function ArtifactCollectionSetupStep(
{
values,
onChange,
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
Automatic Collection Setup
</Typography>


<Typography variant="body2" color="text.secondary">
Configure the Artimation collection instructions used to automatically gather this artifact.
</Typography>



<TextField

label="Target System or Location"

value={
values.collection.automatic.target
}

onChange={
e =>
onChange({

...values,

collection:{

...values.collection,

automatic:{

...values.collection.automatic,

target:e.target.value,

},

},

})

}

/>



<TextField

label="Authentication Requirements"

multiline

rows={3}

value={
values.collection.automatic.authentication
}

onChange={
e =>
onChange({

...values,

collection:{

...values.collection,

automatic:{

...values.collection.automatic,

authentication:e.target.value,

},

},

})

}

/>



<TextField

label="Playwright Collection Instructions"

helperText="Describe the navigation steps Artimation should execute."

multiline

rows={8}

value={
values.collection.automatic.playwrightInstructions
}

onChange={
e =>
onChange({

...values,

collection:{

...values.collection,

automatic:{

...values.collection.automatic,

playwrightInstructions:e.target.value,

},

},

})

}

/>



<TextField

label="Validation Rules"

helperText="Define checks that confirm the collected artifact is valid."

multiline

rows={5}

value={
values.collection.automatic.validationRules
}

onChange={
e =>
onChange({

...values,

collection:{

...values.collection,

automatic:{

...values.collection.automatic,

validationRules:e.target.value,

},

},

})

}

/>



</Box>

)

}

