import EnterpriseWorkspaceShell from "../../../shared/enterprise/components/EnterpriseWorkspaceShell"

import FindingsDashboard from "./FindingsDashboard"

import FindingDetailWorkspace from "./FindingDetailWorkspace"

import FindingRelationships from "./FindingRelationships"

import FindingWorkflowPanel from "./FindingWorkflowPanel"

import FindingOwnerPanel from "./FindingOwnerPanel"


export default function FindingsWorkspacePage(){

return (

<EnterpriseWorkspaceShell

title="Findings"



>

<FindingsDashboard/>

<FindingDetailWorkspace/>

<FindingRelationships/>

<FindingWorkflowPanel/>

<FindingOwnerPanel/>

</EnterpriseWorkspaceShell>

)

}
