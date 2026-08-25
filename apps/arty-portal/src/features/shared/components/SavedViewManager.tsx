import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function SavedViewManager(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Saved Views
</Typography>

<Typography color="text.secondary">
User configurable workspace views.
</Typography>

</CardContent>

</Card>

)

}
