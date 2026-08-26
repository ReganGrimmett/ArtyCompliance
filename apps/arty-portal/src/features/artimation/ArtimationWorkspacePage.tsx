import EnterpriseWorkspaceHeader from '../shared/enterprise/components/standard/EnterpriseWorkspaceHeader'

import {
useEffect,
useState,
} from "react"


import {
Alert,
Box,
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import {
getArtimationRunners,
type ArtimationRunnerReadModel,
} from "../../services/api/artimation"



export default function ArtimationWorkspacePage(){


const [
runners,
setRunners,
]=useState<ArtimationRunnerReadModel[]>([])



const [
error,
setError,
]=useState<string|null>(null)



useEffect(()=>{

getArtimationRunners()
.then(
setRunners
)
.catch(()=>{

setError(
"Unable to load Artimation runners."
)

})


},[])



if(error){

return (
<Alert severity="error">
{error}
</Alert>
)

}



return (

<Stack spacing={2.5}>


<Box>

<EnterpriseWorkspaceHeader
title="Artimation"
description="Automation execution, runners, and capture activity."
/>

</Box>



{
runners.length === 0
?
(
<Alert severity="info">
No Artimation runners available.
</Alert>
)
:
runners.map(
runner=>(

<Card
key={
runner.runnerId
}
variant="outlined"
>

<CardContent>

<Typography variant="subtitle1">
{runner.runnerType}
</Typography>


<Typography>
Status: {runner.status}
</Typography>


</CardContent>

</Card>

)

)

}



</Stack>

)

}
