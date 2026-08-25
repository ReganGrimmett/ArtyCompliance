import {
useEffect,
useState,
} from "react"


import {
Alert,
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import {
getFindingsWorkspace,
type FindingWorkspaceReadModel,
} from "../../services/api/findingsWorkspace"


import {
useArtySession,
} from "../../auth/ArtySessionContext"



import FindingRiskSummaryCards from "./components/FindingRiskSummaryCards"




export default function FindingsWorkspacePage(){

const {
context,
}=useArtySession()


const [
workspace,
setWorkspace,
]=useState<FindingWorkspaceReadModel|null>(
null
)


const [
error,
setError,
]=useState<string|null>(
null
)



useEffect(()=>{

const organizationId =
context?.targetOrganizationId


if(!organizationId){

return

}



void getFindingsWorkspace(
organizationId,
)
.then(setWorkspace)
.catch(()=>{

setError(
"Unable to load findings workspace."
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



if(!workspace){

return (

<Alert severity="info">
Loading findings workspace.
</Alert>

)

}



return (

<Stack spacing={2.5}>


<Typography
variant="h4"
>
Findings / POA&M Workspace
</Typography>


<FindingRiskSummaryCards

summary={

{

totalFindings:
workspace.totalFindings,

openFindings:
workspace.openFindings,

criticalFindings:
workspace.criticalFindings,

highRiskFindings:
workspace.highRiskFindings,

overdueRemediations:
workspace.overdueRemediations,

acceptedRiskItems:
workspace.acceptedRiskItems,

}

}

/>



<Card variant="outlined">

<CardContent>

<Typography variant="h6">
Risk Management Views
</Typography>


<Typography
color="text.secondary"
>

Use filters and saved views to
review findings by status, severity,
ownership, and remediation state.

</Typography>


</CardContent>

</Card>



</Stack>

)

}
