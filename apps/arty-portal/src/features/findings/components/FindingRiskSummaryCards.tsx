import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import type {
FindingWorkspaceSummary,
} from "../models/findingWorkspaceModel"



export default function FindingRiskSummaryCards(
{
summary,
}:{
summary:FindingWorkspaceSummary
}
){

return (

<Stack
direction={{
xs:"column",
md:"row",
}}
spacing={2}
>


<Card variant="outlined">

<CardContent>

<Typography>
Open Findings
</Typography>

<Typography variant="h5">
{summary.openFindings}
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography>
Critical Findings
</Typography>

<Typography variant="h5">
{summary.criticalFindings}
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography>
Overdue Remediation
</Typography>

<Typography variant="h5">
{summary.overdueRemediations}
</Typography>

</CardContent>

</Card>



</Stack>

)

}
