import ProviderDashboard from "./ProviderDashboard"

import OrganizationDashboard from "./OrganizationDashboard"

import ComplianceMetricsPanel from "./ComplianceMetricsPanel"

import RiskTrendPanel from "./RiskTrendPanel"


export default function DashboardWorkspace(){

return (

<section>

<ProviderDashboard/>

<OrganizationDashboard/>

<ComplianceMetricsPanel/>

<RiskTrendPanel/>

</section>

)

}
