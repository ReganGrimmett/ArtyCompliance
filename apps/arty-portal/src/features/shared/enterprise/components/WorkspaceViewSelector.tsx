import {
Button,
Stack,
} from "@mui/material"


export default function WorkspaceViewSelector(
props:{
viewMode:"table"|"card"
onChange:(value:"table"|"card")=>void
}
){

return (

<Stack
direction="row"
spacing={1}
>

<Button
variant={
props.viewMode==="table"
?
"contained"
:
"outlined"
}
onClick={()=>props.onChange("table")}
>
Table
</Button>


<Button
variant={
props.viewMode==="card"
?
"contained"
:
"outlined"
}
onClick={()=>props.onChange("card")}
>
Cards
</Button>


</Stack>

)

}
