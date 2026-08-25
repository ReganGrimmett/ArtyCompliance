import EnterpriseWorkspaceShell from "../../../shared/enterprise/components/EnterpriseWorkspaceShell"

import POAMDashboard from "./POAMDashboard"

import POAMMilestoneTracker from "./POAMMilestoneTracker"

import POAMClosurePanel from "./POAMClosurePanel"


export default function POAMWorkspacePage(){

return (

<EnterpriseWorkspaceShell

title="POA&M"



>

<POAMDashboard/>

<POAMMilestoneTracker/>

<POAMClosurePanel/>

</EnterpriseWorkspaceShell>

)

}
