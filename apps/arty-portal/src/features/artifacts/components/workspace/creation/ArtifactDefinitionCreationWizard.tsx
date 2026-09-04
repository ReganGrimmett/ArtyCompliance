import {
  useState,
} from "react"

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Stack,
} from "@mui/material"

import {
  emptyArtifactDefinitionCreationDraft,
} from "../../../models/artifactDefinitionCreationWizardModel"

import type {
  ArtifactDefinitionCreationDraft,
} from "../../../models/artifactDefinitionCreationWizardModel"


import ArtifactCreationStepper from "./ArtifactCreationStepper"
import ArtifactBasicDetailsStep from "./ArtifactBasicDetailsStep"
import ArtifactMappingStep from "./ArtifactMappingStep"
import ArtifactAssociationsStep from "./ArtifactAssociationsStep"
import ArtifactCollectionSetupStep from "./ArtifactCollectionSetupStep"
import ArtifactReviewCreateStep from "./ArtifactReviewCreateStep"


type Props = {

  open:boolean

  onClose:()=>void

  onCreate:(values:ArtifactDefinitionCreationDraft)=>void

}


export default function ArtifactDefinitionCreationWizard(
{
open,
onClose,
onCreate,
}:Props
){

const [values,setValues] =
useState<ArtifactDefinitionCreationDraft>(
emptyArtifactDefinitionCreationDraft()
)


const [activeStep,setActiveStep] =
useState(0)


const [validationError,setValidationError] =
useState<string | null>(null)


if(!open){

return null

}


const steps =
values.collection.mode === "automatic"
?
[
"Basic Details",
"Framework & Control Mappings",
"Associations",
"Collection Setup",
"Review & Create",
]
:
[
"Basic Details",
"Framework & Control Mappings",
"Associations",
"Review & Create",
]


const validateCreation = () => {

if(!values.identity.name){

return "Artifact name is required."

}


if(
values.collection.mode === "automatic" &&
!values.collection.automatic.playwrightInstructions
){

return "Automation artifacts require collection instructions."

}


return null

}


return (

<Box
sx={{
  width:"100%",
}}
>

<Stack
spacing={3}
>

<ArtifactCreationStepper
steps={steps}
activeStep={activeStep}
/>


{
validationError &&
<Alert severity="error">
{validationError}
</Alert>
}


<Card
sx={{
borderRadius:3,
}}
>

<CardContent>

<Stack spacing={3}>


{
steps[activeStep] === "Basic Details" &&
<ArtifactBasicDetailsStep
values={values}
onChange={setValues}
/>
}


{
steps[activeStep] === "Framework & Control Mappings" &&
<ArtifactMappingStep
values={values}
onChange={setValues}
/>
}


{
steps[activeStep] === "Associations" &&
<ArtifactAssociationsStep
values={values}
onChange={setValues}
/>
}


{
steps[activeStep] === "Collection Setup" &&
<ArtifactCollectionSetupStep
values={values}
onChange={setValues}
/>
}


{
steps[activeStep] === "Review & Create" &&
<ArtifactReviewCreateStep
values={values}
/>
}


</Stack>

</CardContent>

</Card>


<Stack
direction="row"
spacing={2}
sx={{
justifyContent:"space-between",
pt:2,
}}
>


<Button
onClick={onClose}
>
Cancel
</Button>


<Stack
direction="row"
spacing={2}
>


<Button
disabled={activeStep === 0}
onClick={() =>
setActiveStep(
Math.max(
activeStep - 1,
0,
),
)
}
>
Back
</Button>


<Button
variant="contained"
onClick={() => {

if(
steps[activeStep] === "Review & Create"
){

const error =
validateCreation()

if(error){

setValidationError(error)

return

}

setValidationError(null)

onCreate(values)

return

}


setActiveStep(
Math.min(
activeStep + 1,
steps.length - 1,
),
)

}}
>

{
steps[activeStep] === "Review & Create"
?
"Create Artifact Definition"
:
"Next"
}

</Button>

</Stack>

</Stack>


</Stack>

</Box>

)


}

