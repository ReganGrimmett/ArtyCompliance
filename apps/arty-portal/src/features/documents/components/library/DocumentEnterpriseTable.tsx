import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentEnterpriseTable(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Document Library
</Typography>


<Typography color="text.secondary">
Search, filters, saved views, columns, and document health.
</Typography>

</CardContent>

</Card>

)

}
