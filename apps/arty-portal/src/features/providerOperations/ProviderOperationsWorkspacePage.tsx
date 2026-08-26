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
getProviderOperationsPortfolio,
getProviderResources,
getProviderCustomers,
type ProviderOperationsPortfolioReadModel,
type ProviderResourceOperationsReadModel,
type ProviderCustomerOperationsReadModel,
} from "../../services/api/providerOperations"


import {
useArtySession,
} from "../../auth/ArtySessionContext"


import EnterpriseWorkspaceHeader from "../shared/enterprise/components/standard/EnterpriseWorkspaceHeader"



type MetricCardProps = {

label:string

value:string|number

}



function MetricCard({
label,
value,
}:MetricCardProps){

return (

<Card variant="outlined">

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
{label}
</Typography>

<Typography
variant="h5"
sx={{
mt:0.5,
}}
>
{value}
</Typography>

</CardContent>

</Card>

)

}



export default function ProviderOperationsWorkspacePage(){

const {
context,
}=useArtySession()


const providerId =
context?.actorOrganizationId


const [
portfolio,
setPortfolio,
]=useState<ProviderOperationsPortfolioReadModel|null>(
null
)


const [
resources,
setResources,
]=useState<ProviderResourceOperationsReadModel|null>(
null
)


const [
customers,
setCustomers,
]=useState<ProviderCustomerOperationsReadModel|null>(
null
)


const [
error,
setError,
]=useState<string|null>(
null
)



useEffect(()=>{

if(!providerId){

return

}


Promise.all([
getProviderOperationsPortfolio(
providerId,
),
getProviderResources(
providerId,
),
getProviderCustomers(
providerId,
),
])
.then(
([
portfolioResult,
resourcesResult,
customersResult,
])=>{

setPortfolio(
portfolioResult,
)

setResources(
resourcesResult,
)

setCustomers(
customersResult,
)

},
)
.catch(()=>{

setError(
"Unable to load provider operations.",
)

})


},[
providerId,
])



if(!providerId){

return (

<Alert severity="info">
Provider workspace context is required.
</Alert>

)

}



if(error){

return (

<Alert severity="error">
{error}
</Alert>

)

}



if(
!portfolio ||
!resources ||
!customers
){

return (

<Alert severity="info">
Loading provider operations.
</Alert>

)

}



return (

<Stack spacing={3}>


<EnterpriseWorkspaceHeader
title="Provider Operations"
description="Provider delivery, resource capacity, customer portfolio, and operational health."
/>


<Stack spacing={1.5}>

<Typography variant="h6">
Delivery Portfolio
</Typography>

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
sm:"repeat(2,minmax(0,1fr))",
xl:"repeat(5,minmax(0,1fr))",
},
gap:2,
}}
>

<MetricCard
label="MANAGED ORGANIZATIONS"
value={portfolio.managedOrganizations}
/>

<MetricCard
label="ACTIVE ASSESSMENTS"
value={portfolio.activeAssessments}
/>

<MetricCard
label="COMPLETED ASSESSMENTS"
value={portfolio.completedAssessments}
/>

<MetricCard
label="OPEN FINDINGS"
value={portfolio.openFindings}
/>

<MetricCard
label="AVERAGE DELIVERY"
value={`${portfolio.averageDeliveryProgress}%`}
/>

</Box>

</Stack>


<Stack spacing={1.5}>

<Typography variant="h6">
Resource Capacity
</Typography>

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
sm:"repeat(2,minmax(0,1fr))",
lg:"repeat(3,minmax(0,1fr))",
},
gap:2,
}}
>

<MetricCard
label="TOTAL RESOURCES"
value={resources.totalResources}
/>

<MetricCard
label="ASSIGNED ASSESSMENTS"
value={resources.assignedAssessments}
/>

<MetricCard
label="AVAILABLE CAPACITY"
value={resources.availableCapacity}
/>

</Box>

</Stack>


<Stack spacing={1.5}>

<Typography variant="h6">
Customer Portfolio
</Typography>

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
sm:"repeat(2,minmax(0,1fr))",
lg:"repeat(3,minmax(0,1fr))",
},
gap:2,
}}
>

<MetricCard
label="CUSTOMERS"
value={customers.customerCount}
/>

<MetricCard
label="ASSESSMENTS IN PROGRESS"
value={customers.assessmentsInProgress}
/>

<MetricCard
label="ASSESSMENTS COMPLETED"
value={customers.assessmentsCompleted}
/>

</Box>

</Stack>


</Stack>

)

}
