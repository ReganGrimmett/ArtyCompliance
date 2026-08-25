import {
Card,
CardContent,
Chip,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

assessmentDocumentPreview,

sspSectionPreview,

calculateDocumentReadiness,

} from "../models/assessmentDocumentsWorkspaceModel"



export default function AssessmentDocumentsSSPWorkspace(){

const readiness=
calculateDocumentReadiness(
assessmentDocumentPreview
)


return (

<EnterpriseWorkspaceLayout

title="Documents & SSP"

description="Manage assessment documents, SSP sections, versions, and requirement relationships."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Document Readiness

</Typography>


<Typography>

Total Documents: {readiness.total}

</Typography>


<Typography>

Approved / Locked: {readiness.approved}

</Typography>


<Typography>

Needs Attention: {readiness.attention}

</Typography>


</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Documents

</Typography>


{
assessmentDocumentPreview.map(
document=>(

<Stack

key={document.id}

sx={{
gap:1,
mb:1,
}}

>

<Typography>

{document.name}

</Typography>


<Typography
color="text.secondary"
>

{document.type}
|
{document.version}
|
{document.owner}

</Typography>


<Chip
size="small"
label={document.status}
/>


<Typography>

Requirements:
{document.requirements.join(", ")}

</Typography>


</Stack>

)
)

}

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

SSP Sections

</Typography>


{
sspSectionPreview.map(
section=>(

<Typography
key={section.id}
>

{section.title}
|
{section.completion}

</Typography>

)
)

}

</CardContent>

</Card>


</Stack>

</EnterpriseWorkspaceLayout>

)

}
