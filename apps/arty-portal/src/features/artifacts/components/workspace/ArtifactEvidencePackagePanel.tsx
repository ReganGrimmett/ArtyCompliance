import {
 Card,
 CardContent,
 Chip,
 Divider,
 Stack,
 Typography,
} from "@mui/material"

import {
 evidencePackagePreview,
} from "../../models/artifactEvidenceWorkspaceModel"


export default function ArtifactEvidencePackagePanel(){

const completion =
Math.round(
(
evidencePackagePreview.collected /
evidencePackagePreview.required
)
*
100
)


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Stack
direction="row"
sx={{
justifyContent:"space-between",
alignItems:"center",
}}
>

<Typography
sx={{
fontWeight:700,
}}
>
Evidence Package
</Typography>


<Chip
label={
evidencePackagePreview.state
}
/>

</Stack>


<Typography
color="text.secondary"
>
Governed evidence package lifecycle and assessment readiness.
</Typography>


<Divider />


<Typography>
Completion:
{" "}
{completion}%
</Typography>


<Typography>
Required Evidence:
{" "}
{evidencePackagePreview.required}
</Typography>


<Typography>
Collected:
{" "}
{evidencePackagePreview.collected}
</Typography>


<Typography>
Validated:
{" "}
{evidencePackagePreview.validated}
</Typography>


<Typography>
Missing:
{" "}
{evidencePackagePreview.missing}
</Typography>


<Divider />


<Stack
direction="row"
spacing={1}
sx={{
flexWrap:"wrap",
}}
>

{
[
"Draft",
"Generated",
"Validated",
"Released",
"Archived",
].map(
state=>(

<Chip
key={state}
label={state}
variant={
state === evidencePackagePreview.state
?
"filled"
:
"outlined"
}
/>

)

)

}

</Stack>


</Stack>

</CardContent>

</Card>

)

}

