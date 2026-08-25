import {
 Box,
 Typography,
} from "@mui/material"


export default function EnterpriseSSPEditor(){

return (

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
md:"280px 1fr"
},
gap:2
}}
>

<Box>

<Typography sx={{fontWeight:700}}>
Sections
</Typography>

</Box>


<Box>

<Typography sx={{fontWeight:700}}>
SSP Editor
</Typography>

</Box>


</Box>

)

}
