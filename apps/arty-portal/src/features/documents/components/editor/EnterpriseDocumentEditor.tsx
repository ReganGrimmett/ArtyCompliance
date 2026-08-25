import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function EnterpriseDocumentEditor(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Document Editor
</Typography>

<Typography color="text.secondary">
Rich editing, autosave, locking, and version control.
</Typography>

</CardContent>

</Card>

)

}
