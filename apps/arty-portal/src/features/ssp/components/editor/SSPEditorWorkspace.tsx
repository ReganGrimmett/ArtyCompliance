import {
 Box,
 Typography,
} from "@mui/material"


export default function SSPEditorWorkspace(){

return (

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
md:"300px 1fr"
},
gap:2
}}
>

<Box>

<Typography sx={{fontWeight:700}}>
SSP Sections
</Typography>

</Box>


<Box>

<Typography sx={{fontWeight:700}}>
Implementation Statement Editor
</Typography>

</Box>

</Box>

)

}
