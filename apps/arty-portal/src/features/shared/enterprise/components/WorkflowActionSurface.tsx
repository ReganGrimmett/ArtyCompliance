import {
 Button,
 Stack,
} from "@mui/material"


export default function WorkflowActionSurface(){

return (

<Stack direction="row" spacing={1}>

<Button variant="contained">
Primary Action
</Button>

<Button variant="outlined">
Secondary Action
</Button>

</Stack>

)

}
