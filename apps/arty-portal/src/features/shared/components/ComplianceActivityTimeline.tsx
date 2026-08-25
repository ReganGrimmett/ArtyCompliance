import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function ComplianceActivityTimeline(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Compliance Activity History
</Typography>

<Typography color="text.secondary">
Historical actions across compliance objects.
</Typography>

</CardContent>

</Card>

)

}
