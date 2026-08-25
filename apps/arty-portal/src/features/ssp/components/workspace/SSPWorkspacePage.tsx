import EnterpriseWorkspaceShell from "../../../shared/enterprise/components/EnterpriseWorkspaceShell"

import SSPDashboard from "./SSPDashboard"

import SSPSectionNavigation from "./SSPSectionNavigation"

import SSPEditor from "./SSPEditor"

import SSPTraceabilityPanel from "./SSPTraceabilityPanel"

import SSPAutosaveIndicator from "./SSPAutosaveIndicator"

import SSPVersionHistory from "./SSPVersionHistory"

import SSPChangeTracking from "./SSPChangeTracking"

import SSPSectionStatus from "./SSPSectionStatus"


export default function SSPWorkspacePage(){

return (

<EnterpriseWorkspaceShell

title="SSP"



>

<SSPDashboard/>

<SSPSectionNavigation/>

<SSPEditor/>

<SSPAutosaveIndicator/>

<SSPSectionStatus/>

<SSPVersionHistory/>

<SSPChangeTracking/>

<SSPTraceabilityPanel/>

</EnterpriseWorkspaceShell>

)

}
