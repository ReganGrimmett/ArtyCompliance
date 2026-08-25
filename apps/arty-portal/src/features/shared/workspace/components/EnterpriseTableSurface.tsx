import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EnterpriseTableSurface(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Enterprise Table
</Typography>

<Typography color="text.secondary">
Search, filters, sorting, columns, and saved views.
</Typography>

</CardContent>

</Card>

)

}
