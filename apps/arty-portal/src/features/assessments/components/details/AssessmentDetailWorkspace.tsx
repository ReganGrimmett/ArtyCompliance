import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import {
assessmentDetailSections,
} from "../../models/assessmentDetailModel"


export default function AssessmentDetailWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Detail"

description="Assessment execution workspace"

>

<Stack spacing={2}>

{
assessmentDetailSections.map(
section=>(

<Card
key={section.id}
variant="outlined"
>

<CardContent>

<Typography
variant="h6"
>

{section.label}

</Typography>


<Typography
color="text.secondary"
>

{section.description}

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
