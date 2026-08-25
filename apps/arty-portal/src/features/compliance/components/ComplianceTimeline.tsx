import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function ComplianceTimeline(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Compliance History
</Typography>

<Typography color="text.secondary">
Immutable activity history across compliance objects.
</Typography>

</CardContent>

</Card>

)

}
