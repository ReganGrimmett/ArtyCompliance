import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function DocumentFunctionalEditor(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Document Editor
</Typography>

<Typography color="text.secondary">
Editing, autosave, locking, and version control.
</Typography>

</CardContent>

</Card>

)

}
