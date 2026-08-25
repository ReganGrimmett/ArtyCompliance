import {
Card,
CardContent,
Typography,
Stack,
} from "@mui/material"


import {
globalSearchPreview,
} from "../models/search/globalSearchModel"



export default function GlobalSearchPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Global Search

</Typography>


<Stack spacing={1}>

{
globalSearchPreview.map(
result=>(

<Typography
key={result.id}
>

{result.title}
|
{result.type}

</Typography>

)
)

}

</Stack>

</CardContent>

</Card>

)

}
