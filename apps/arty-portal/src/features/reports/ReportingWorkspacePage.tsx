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
getPortfolioReport,
getEvidenceHealthReport,
getRiskPostureReport,
type CompliancePortfolioReadModel,
type EvidenceHealthReadModel,
type RiskPostureReadModel,
} from "../../services/api/reporting"



import {
useArtySession,
} from "../../auth/ArtySessionContext"



export default function ReportingWorkspacePage(){

const {
context,
}=useArtySession()



const [
portfolio,
setPortfolio,
]=useState<CompliancePortfolioReadModel|null>(
null
)


const [
evidence,
setEvidence,
]=useState<EvidenceHealthReadModel|null>(
null
)


const [
risk,
setRisk,
]=useState<RiskPostureReadModel|null>(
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


Promise.all([
getPortfolioReport(organizationId),
getEvidenceHealthReport(organizationId),
getRiskPostureReport(organizationId),
])
.then(
([
portfolioResult,
evidenceResult,
riskResult,
])=>{

setPortfolio(
portfolioResult
)

setEvidence(
evidenceResult
)

setRisk(
riskResult
)

},
)
.catch(()=>{

setError(
"Unable to load reporting data."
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



if(
!portfolio ||
!evidence ||
!risk
){

return (
<Alert severity="info">
Loading analytics workspace.
</Alert>
)

}



return (

<Stack spacing={2.5}>


<Box>

<Typography
variant="h4"
>
Reporting & Analytics
</Typography>


<Typography
color="text.secondary"
>
Compliance posture, evidence health,
and organizational risk analytics.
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
Readiness
</Typography>


<Typography variant="h5">
{portfolio.averageReadinessPercent}%
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography>
Evidence Health
</Typography>


<Typography variant="h5">
{evidence.healthPercent}%
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography>
Open Findings
</Typography>


<Typography variant="h5">
{portfolio.openFindings}
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography>
Critical Risk
</Typography>


<Typography variant="h5">
{risk.criticalFindings}
</Typography>

</CardContent>

</Card>


</Box>


</Stack>

)

}
