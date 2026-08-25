import {
Typography,
Paper,
} from "@mui/material"


export default function WorkspaceSelectionPanel(
props:{
object?:{
name:string
status:string
}
}
){

if(!props.object){

return null

}

return (

<Paper
variant="outlined"
sx={{
padding:2,
}}
>

<Typography
sx={{
fontWeight:700,
}}
>

{props.object.name}

</Typography>

<Typography
color="text.secondary"
>

{props.object.status}

</Typography>

</Paper>

)

}
