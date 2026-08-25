import {
Stack,
Typography,
Card,
CardContent,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
assessmentRequirementPreview,
} from "../models/assessmentRequirementModel"


export default function AssessmentRequirementsWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Requirements"

description="Review assessment domains, controls, objectives, and readiness."

>

<Stack spacing={2}>

{
assessmentRequirementPreview.map(
domain=>(

<Card
key={domain.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{domain.name}

</Typography>


{
domain.controls.map(
control=>(

<Stack
key={control.id}
spacing={1}
>

<Typography>

{control.name}

</Typography>


{
control.objectives.map(
objective=>(

<Typography
key={objective.id}
>

{objective.name}
:
{objective.status}
(
{objective.evidenceCount}
evidence)

</Typography>

)
)
}

</Stack>

)
)
}

</CardContent>

</Card>

)
)

}

</Stack>

</EnterpriseWorkspaceLayout>

)

}
