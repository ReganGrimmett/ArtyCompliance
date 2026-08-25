import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function UnauthorizedWorkspaceAccess(){

return (

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Access Restricted

</Typography>


<Typography>

You do not have permission to view this workspace area.

</Typography>


</CardContent>

</Card>

)

}
