import {
  Step,
  StepLabel,
  Stepper,
} from "@mui/material"

type Props = {
  steps:string[]
  activeStep:number
}

export default function ArtifactCreationStepper(
{
  steps,
  activeStep,
}:Props
){

return (

<Stepper activeStep={activeStep}>

{
steps.map(
step => (

<Step key={step}>

<StepLabel>
{step}
</StepLabel>

</Step>

)
)
}

</Stepper>

)

}
