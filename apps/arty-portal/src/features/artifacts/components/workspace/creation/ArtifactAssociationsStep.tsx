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


export default function ArtifactAssociationsStep(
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
Artifact Associations
</Typography>


<Typography variant="body2">
Configure where this artifact participates in Arty workflows.
</Typography>


<TextField

label="Owning Organization"

placeholder="Organization identifier"

value={
values.governance.lifecycle
}

onChange={
e =>
onChange({

...values,

governance:{

...values.governance,

lifecycle:e.target.value

}

})
}

/>


<TextField

label="Assessment Usage"

placeholder="Describe assessments that consume this artifact."

value={
values.governance.reviewFrequency
}

onChange={
e =>
onChange({

...values,

governance:{

...values.governance,

reviewFrequency:e.target.value

}

})
}

/>


<TextField

label="Governance Notes"

placeholder="Additional ownership or relationship notes."

multiline

rows={4}

value={
values.governance.retention
}

onChange={
e =>
onChange({

...values,

governance:{

...values.governance,

retention:e.target.value

}

})
}

/>


</Box>

)

}

