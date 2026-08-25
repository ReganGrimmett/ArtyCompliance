import EnterpriseWorkspaceShell from "../../../shared/enterprise/components/EnterpriseWorkspaceShell"

import EvidenceHealthDashboard from "./EvidenceHealthDashboard"

import EvidenceRequestPanel from "./EvidenceRequestPanel"

import EvidenceRelationshipPanel from "./EvidenceRelationshipPanel"


export default function EvidenceWorkspacePage(){

return (

<EnterpriseWorkspaceShell

title="Evidence"



>

<EvidenceHealthDashboard/>

<EvidenceRequestPanel/>

<EvidenceRelationshipPanel/>

</EnterpriseWorkspaceShell>

)

}
