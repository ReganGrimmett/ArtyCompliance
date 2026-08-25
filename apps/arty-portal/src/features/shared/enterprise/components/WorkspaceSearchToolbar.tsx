import {
Stack,
TextField,
Button,
} from "@mui/material"


export default function WorkspaceSearchToolbar(
props:{
search:string
onSearch:(value:string)=>void
}
){

return (

<Stack
direction="row"
spacing={2}
>

<TextField
size="small"
placeholder="Search workspace"
value={props.search}
onChange={
event =>
props.onSearch(
event.target.value,
)
}
/>

<Button
variant="outlined"
>
Filters
</Button>

<Button
variant="outlined"
>
Refresh
</Button>

</Stack>

)

}
