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



export default function ReportingWorkspacePage(){

const {
context,
}=useArtySession()


const organizationId =
context?.targetOrganizationId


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

if(!organizationId){

return

}


Promise.all([
getPortfolioReport(
organizationId,
),
getEvidenceHealthReport(
organizationId,
),
getRiskPostureReport(
organizationId,
),
])
.then(
([
portfolioResult,
evidenceResult,
riskResult,
])=>{

setPortfolio(
portfolioResult,
)

setEvidence(
evidenceResult,
)

setRisk(
riskResult,
)

},
)
.catch(()=>{

setError(
"Unable to load reporting data.",
)

})


},[
organizationId,
])



if(!organizationId){

return (

<Alert severity="info">
Select an organization workspace.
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

<Stack spacing={3}>


<EnterpriseWorkspaceHeader
title="Reporting & Analytics"
description="Compliance portfolio, evidence health, and organizational risk posture."
/>


<Stack spacing={1.5}>

<Typography variant="h6">
Compliance Portfolio
</Typography>

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
sm:"repeat(2,minmax(0,1fr))",
xl:"repeat(4,minmax(0,1fr))",
},
gap:2,
}}
>

<MetricCard
label="ACTIVE ASSESSMENTS"
value={portfolio.activeAssessments}
/>

<MetricCard
label="AVERAGE READINESS"
value={`${portfolio.averageReadinessPercent}%`}
/>

<MetricCard
label="FRAMEWORK COVERAGE"
value={portfolio.frameworkCoverageCount}
/>

<MetricCard
label="OPEN FINDINGS"
value={portfolio.openFindings}
/>

</Box>

</Stack>


<Stack spacing={1.5}>

<Typography variant="h6">
Evidence Health
</Typography>

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
sm:"repeat(2,minmax(0,1fr))",
xl:"repeat(4,minmax(0,1fr))",
},
gap:2,
}}
>

<MetricCard
label="HEALTH"
value={`${evidence.healthPercent}%`}
/>

<MetricCard
label="APPROVED"
value={evidence.approvedEvidenceItems}
/>

<MetricCard
label="MISSING"
value={evidence.missingEvidenceItems}
/>

<MetricCard
label="EXPIRING"
value={evidence.expiringEvidenceItems}
/>

</Box>

</Stack>


<Stack spacing={1.5}>

<Typography variant="h6">
Risk Posture
</Typography>

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
sm:"repeat(2,minmax(0,1fr))",
xl:"repeat(4,minmax(0,1fr))",
},
gap:2,
}}
>

<MetricCard
label="CRITICAL FINDINGS"
value={risk.criticalFindings}
/>

<MetricCard
label="HIGH FINDINGS"
value={risk.highFindings}
/>

<MetricCard
label="ACCEPTED RISKS"
value={risk.acceptedRisks}
/>

<MetricCard
label="OVERDUE REMEDIATIONS"
value={risk.overdueRemediations}
/>

</Box>

</Stack>


</Stack>

)

}
