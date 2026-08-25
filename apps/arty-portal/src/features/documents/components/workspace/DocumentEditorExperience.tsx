import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentEditorExperience(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Document Editor
</Typography>


<Typography color="text.secondary">
Editing, autosave, locking, versions, and history.
</Typography>

</CardContent>

</Card>

)

}
