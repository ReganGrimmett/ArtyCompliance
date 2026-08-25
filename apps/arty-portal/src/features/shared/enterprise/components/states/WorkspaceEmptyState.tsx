import {
Card,
CardContent,
Typography,
} from "@mui/material"


interface Props {

title?:string

description?:string

}


export default function WorkspaceEmptyState({

title="No Data Available",

description="There are currently no records to display.",

}:Props){

return (

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{title}

</Typography>


<Typography>

{description}

</Typography>


</CardContent>

</Card>

)

}
