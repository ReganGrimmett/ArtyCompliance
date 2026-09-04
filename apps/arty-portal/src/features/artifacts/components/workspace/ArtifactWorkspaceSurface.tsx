import {
  Box,
  Divider,
  Paper,
} from "@mui/material"


type Props = {

  inventory:React.ReactNode

  detail:React.ReactNode

  context?:React.ReactNode

}


export default function ArtifactWorkspaceSurface(
props:Props,
){

return (

<Box
sx={{
display:"flex",
flexDirection:{
xs:"column",
lg:"row",
},
gap:2,
width:"100%",
alignItems:"stretch",
}}
>


<Paper
variant="outlined"
sx={{
flex:{
lg:"0 0 25%",
},
minHeight:{
xs:"auto",
lg:700,
},
overflow:"auto",
p:2,
}}
>

{props.inventory}

</Paper>


<Divider
orientation="vertical"
flexItem
sx={{
display:{
xs:"none",
lg:"block",
},
}}
/>


<Paper
variant="outlined"
sx={{
flex:{
lg:"1 1 auto",
},
minHeight:{
xs:"auto",
lg:700,
},
overflow:"auto",
p:3,
}}
>

{props.detail}

</Paper>


{
props.context &&
<>

<Divider
orientation="vertical"
flexItem
sx={{
display:{
xs:"none",
lg:"block",
},
}}
/>


<Paper
variant="outlined"
sx={{
flex:{
lg:"0 0 25%",
},
minHeight:{
xs:"auto",
lg:700,
},
overflow:"auto",
p:2,
}}
>

{props.context}

</Paper>

</>

}


</Box>

)

}

