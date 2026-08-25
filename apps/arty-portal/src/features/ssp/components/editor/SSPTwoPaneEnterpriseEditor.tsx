import {
Box,
Typography,
} from "@mui/material"


export default function SSPTwoPaneEnterpriseEditor(){

return (

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
md:"320px 1fr"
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
Statement Editor
</Typography>
</Box>

</Box>

)

}
