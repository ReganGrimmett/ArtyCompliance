import {
Stack,
Typography,
} from "@mui/material"


interface Props {

title:string

description?:string

}



export default function EnterpriseWorkspaceHeader({

title,

description,

}:Props){

return (

<Stack
sx={{
gap:1,
mb:2,
}}
>

<Typography
variant="h5"
sx={{
fontWeight:700,
}}
>

{title}

</Typography>


{
description &&

<Typography
color="text.secondary"
>

{description}

</Typography>

}

</Stack>

)

}
