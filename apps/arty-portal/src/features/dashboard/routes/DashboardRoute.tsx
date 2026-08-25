import EnterpriseWorkspaceLayout from "../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import EnterpriseDashboardShell from "../components/EnterpriseDashboardShell"


export default function DashboardRoute(){

return (

<EnterpriseWorkspaceLayout

title="Dashboard"

description="Enterprise compliance operations overview."

>

<EnterpriseDashboardShell />

</EnterpriseWorkspaceLayout>

)

}
