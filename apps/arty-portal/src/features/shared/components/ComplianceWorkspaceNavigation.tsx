import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function ComplianceWorkspaceNavigation(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Compliance Workspaces
</Typography>

<Typography color="text.secondary">
Documents, artifacts, evidence, SSP, findings, POA&M, and frameworks.
</Typography>

</CardContent>

</Card>

)

}
