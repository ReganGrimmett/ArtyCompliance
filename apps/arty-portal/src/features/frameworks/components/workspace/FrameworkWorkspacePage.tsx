import EnterpriseWorkspaceShell from "../../../shared/enterprise/components/EnterpriseWorkspaceShell"

import FrameworkLibrary from "./FrameworkLibrary"

import FrameworkHierarchyExplorer from "./FrameworkHierarchyExplorer"

import FrameworkDetails from "./FrameworkDetails"

import FrameworkRequirementMapping from "./FrameworkRequirementMapping"

import FrameworkAssessmentUsage from "./FrameworkAssessmentUsage"

import FrameworkTraceabilityPanel from "./FrameworkTraceabilityPanel"


export default function FrameworkWorkspacePage(){

return (

<EnterpriseWorkspaceShell

title="Frameworks"



>

<FrameworkLibrary/>

<FrameworkHierarchyExplorer/>

<FrameworkDetails/>

<FrameworkRequirementMapping/>

<FrameworkAssessmentUsage/>

<FrameworkTraceabilityPanel/>

</EnterpriseWorkspaceShell>

)

}
