import {
Button,
Stack,
} from "@mui/material"


export default function DocumentApprovalWorkflow(){

return (

<Stack direction="row" spacing={1}>

<Button variant="contained">
Submit Review
</Button>

<Button variant="outlined">
Approve
</Button>

<Button variant="outlined">
Request Changes
</Button>

</Stack>

)

}
