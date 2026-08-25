import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FrameworkVersionManagementPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Version Management
</Typography>

<Typography color="text.secondary">
Compare, publish, archive, and restore versions.
</Typography>

</CardContent>

</Card>

)

}
