import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function SSPVersionHistoryPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Version History
</Typography>

<Typography color="text.secondary">
Compare and restore SSP versions.
</Typography>

</CardContent>

</Card>

)

}
