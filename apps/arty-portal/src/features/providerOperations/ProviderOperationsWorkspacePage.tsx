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



export default function ProviderOperationsWorkspacePage(){

const {
context,
}=useArtySession()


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

const providerId =
context?.actorOrganizationId


if(!providerId){

return

}


Promise.all([
getProviderOperationsPortfolio(providerId),
getProviderResources(providerId),
getProviderCustomers(providerId),
])
.then(
([
portfolioResult,
resourcesResult,
customersResult,
])=>{

setPortfolio(
portfolioResult
)

setResources(
resourcesResult
)

setCustomers(
customersResult
)

},
)
.catch(()=>{

setError(
"Unable to load provider operations."
)

})


},[
context?.actorOrganizationId,
])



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

<Stack spacing={2.5}>


<Box>

<Typography variant="h4">
Provider Operations
</Typography>


<Typography color="text.secondary">
Operational management for provider delivery,
customers, and resources.
</Typography>

</Box>



<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
md:"repeat(2,minmax(0,1fr))",
xl:"repeat(4,minmax(0,1fr))",
},
gap:2,
}}
>


<Card variant="outlined">
<CardContent>

<Typography>
Managed Organizations
</Typography>

<Typography variant="h5">
{portfolio.managedOrganizations}
</Typography>

</CardContent>
</Card>



<Card variant="outlined">
<CardContent>

<Typography>
Active Assessments
</Typography>

<Typography variant="h5">
{portfolio.activeAssessments}
</Typography>

</CardContent>
</Card>



<Card variant="outlined">
<CardContent>

<Typography>
Resources
</Typography>

<Typography variant="h5">
{resources.totalResources}
</Typography>

</CardContent>
</Card>



<Card variant="outlined">
<CardContent>

<Typography>
Customers
</Typography>

<Typography variant="h5">
{customers.customerCount}
</Typography>

</CardContent>
</Card>


</Box>



</Stack>

)

}
