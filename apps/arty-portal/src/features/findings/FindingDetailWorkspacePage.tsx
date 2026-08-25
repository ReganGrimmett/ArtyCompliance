import {
Alert,
Stack,
Typography,
} from "@mui/material"


import {
useParams,
} from "react-router-dom"



export default function FindingDetailWorkspacePage(){

const {
findingId,
}=useParams()



return (

<Stack spacing={2}>

<Typography variant="h4">
Finding Detail
</Typography>


<Alert severity="info">

Finding workspace:
{findingId}

</Alert>


</Stack>

)

}
