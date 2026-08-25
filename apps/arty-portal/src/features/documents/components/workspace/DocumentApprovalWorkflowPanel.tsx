import {
 Button,
 Stack,
} from "@mui/material"


export default function DocumentApprovalWorkflowPanel(){

return (

<Stack direction="row" spacing={1}>

<Button variant="contained">
Submit Review
</Button>

<Button variant="outlined">
Approve
</Button>

<Button variant="outlined">
Reject
</Button>

</Stack>

)

}
