import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function WorkspaceBoundaryIndicator(){

return (

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Active Workspace Boundary

</Typography>


<Typography>

Current Organization / Provider context protected

</Typography>


<Typography>

Tenant isolation active

</Typography>


</CardContent>

</Card>

)

}
