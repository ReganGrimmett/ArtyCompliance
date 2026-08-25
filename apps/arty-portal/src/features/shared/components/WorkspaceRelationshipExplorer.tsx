import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function WorkspaceRelationshipExplorer(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Related Compliance Objects
</Typography>

<Typography color="text.secondary">
Frameworks, requirements, evidence, assessments, findings, and remediation.
</Typography>

</CardContent>

</Card>

)

}
