import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function RelationshipExplorer(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
 Relationship Explorer
</Typography>


<Typography color="text.secondary">
Trace compliance relationships across objects.
</Typography>

</CardContent>

</Card>

)

}
