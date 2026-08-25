import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
assessmentEvidencePreview,
evidenceReadinessPreview,
} from "../models/assessmentEvidenceModel"


export default function AssessmentEvidenceWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Evidence"

description="Manage assessment evidence relationships, readiness, and ownership."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Evidence Readiness

</Typography>


{
evidenceReadinessPreview.map(
item=>(

<Typography
key={item.label}
>

{item.label}: {item.value}

</Typography>

)
)
}

</CardContent>

</Card>



{
assessmentEvidencePreview.map(
evidence=>(

<Card
key={evidence.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{evidence.name}

</Typography>


<Typography>

Type: {evidence.artifactType}

</Typography>


<Typography>

Ownership: {evidence.ownership}

</Typography>


<Typography>

State: {evidence.state}

</Typography>


<Typography>

Requirement: {evidence.requirement}

</Typography>


</CardContent>

</Card>

)
)


}


</Stack>

</EnterpriseWorkspaceLayout>

)

}
