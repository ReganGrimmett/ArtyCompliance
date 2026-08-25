import {
Typography,
Paper,
} from "@mui/material"


export default function WorkspaceEmptyState(
props:{
message?:string
}
){

return (

<Paper
variant="outlined"
sx={{
padding:3,
textAlign:"center",
}}
>

<Typography
color="text.secondary"
>

{props.message ?? "No workspace items available"}

</Typography>

</Paper>

)

}
