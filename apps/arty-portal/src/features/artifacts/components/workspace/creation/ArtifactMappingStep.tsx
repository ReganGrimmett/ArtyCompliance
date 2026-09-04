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


export default function ArtifactMappingStep(
{
  values,
  onChange,
}:Props
){

const mappings = values.mappings


return (

<Box
sx={{
display:"grid",
gap:2,
}}
>


<Typography variant="h6">
Framework & Control Mapping
</Typography>


<TextField

label="Frameworks"

helperText="Enter supported frameworks separated by commas."

value={
mappings.frameworks.join(", ")
}

onChange={
e =>
onChange({

...values,

mappings:{

...mappings,

frameworks:
e.target.value
.split(",")
.map(
item=>item.trim()
)
.filter(Boolean)

}

})
}

/>


<TextField

label="Controls"

helperText="Controls associated with this artifact."

value={
mappings.controls.join(", ")
}

onChange={
e =>
onChange({

...values,

mappings:{

...mappings,

controls:
e.target.value
.split(",")
.map(
item=>item.trim()
)
.filter(Boolean)

}

})
}

/>


<TextField

label="Objectives"

helperText="Objectives that can consume this artifact."

value={
mappings.objectives.join(", ")
}

onChange={
e =>
onChange({

...values,

mappings:{

...mappings,

objectives:
e.target.value
.split(",")
.map(
item=>item.trim()
)
.filter(Boolean)

}

})
}

/>


</Box>

)

}

