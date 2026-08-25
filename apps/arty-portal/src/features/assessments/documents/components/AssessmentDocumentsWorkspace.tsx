import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
assessmentDocumentPreview,
sspSectionPreview,
} from "../models/assessmentDocumentWorkspaceModel"


export default function AssessmentDocumentsWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Documents"

description="Manage governed documents, SSP content, and preparation package readiness."

>

<Stack spacing={2.5}>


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

{section.title}: {section.status}

</Typography>

)
)
}


</CardContent>

</Card>



{
assessmentDocumentPreview.map(
document=>(

<Card
key={document.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{document.name}

</Typography>


<Typography>

Version: {document.version}

</Typography>


<Typography>

Ownership: {document.ownership}

</Typography>


<Typography>

State: {document.state}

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
