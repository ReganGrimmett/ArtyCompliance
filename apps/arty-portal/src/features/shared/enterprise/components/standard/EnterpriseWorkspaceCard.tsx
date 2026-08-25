import {
Card,
CardContent,
Typography,
} from "@mui/material"


interface Props {

title:string

children:React.ReactNode

}



export default function EnterpriseWorkspaceCard({

title,

children,

}:Props){

return (

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
mb:1,
}}
>

{title}

</Typography>


{children}


</CardContent>

</Card>

)

}
