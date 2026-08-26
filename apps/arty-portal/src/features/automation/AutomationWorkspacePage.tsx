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
getAutomationRules,
type AutomationRuleReadModel,
} from "../../services/api/automation"



import {
useArtySession,
} from "../../auth/ArtySessionContext"



export default function AutomationWorkspacePage(){

const {
context,
}=useArtySession()



const [
rules,
setRules,
]=useState<AutomationRuleReadModel[]>([])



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


getAutomationRules(
organizationId
)
.then(
setRules
)
.catch(()=>{

setError(
"Unable to load automation rules."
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
title="Automation"
description="Configure governed workflow automation."
/>

</Box>



{
rules.length === 0
?
(
<Alert severity="info">
No automation rules configured.
</Alert>
)
:
rules.map(
rule=>(

<Card
key={
rule.ruleId
}
variant="outlined"
>

<CardContent>

<Typography variant="subtitle1">
{rule.triggerType}
</Typography>


<Typography color="text.secondary">
Action: {rule.actionType}
</Typography>


<Typography variant="caption">
{
rule.enabled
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
