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
getArtimationAutomations,
type ArtimationAutomationDefinitionReadModel,
} from "../../services/api/artimationAutomation"



import {
useArtySession,
} from "../../auth/ArtySessionContext"



export default function ArtimationAutomationWorkspacePage(){

const {
context,
}=useArtySession()



const [
automations,
setAutomations,
]=useState<ArtimationAutomationDefinitionReadModel[]>([])



const [
error,
setError,
]=useState<string|null>(null)



useEffect(()=>{

const organizationId =
context?.targetOrganizationId


if(!organizationId){

return

}


getArtimationAutomations(
organizationId
)
.then(
setAutomations
)
.catch(()=>{

setError(
"Unable to load Artimation automations."
)

})


},[
context?.targetOrganizationId,
])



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
title="Artimation Automations"
description="Configure governed automation definitions."
/>

</Box>



{
automations.length === 0
?
(
<Alert severity="info">
No Artimation automations configured.
</Alert>
)
:
automations.map(
automation=>(

<Card
key={
automation.automationId
}
variant="outlined"
>

<CardContent>

<Typography variant="subtitle1">
{automation.name}
</Typography>


<Typography>
Trigger: {automation.triggerType}
</Typography>


<Typography>
Runner: {automation.runnerType}
</Typography>


<Typography variant="caption">
{
automation.enabled
?
"Enabled"
:
"Disabled"
}
</Typography>

</CardContent>

</Card>

)

)

}



</Stack>

)

}
