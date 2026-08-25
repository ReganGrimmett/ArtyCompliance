import EnterpriseWorkspaceShell from "../../../shared/enterprise/components/EnterpriseWorkspaceShell"

import ArtifactLibrary from "./ArtifactLibrary"

import ArtifactRelationshipPanel from "./ArtifactRelationshipPanel"


export default function ArtifactWorkspacePage(){

return (

<EnterpriseWorkspaceShell

title="Artifacts"



>

<ArtifactLibrary/>

<ArtifactRelationshipPanel/>

</EnterpriseWorkspaceShell>

)

}
