import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
artifactLibraryPreview,
} from "../../models/artifactLibraryModel"


export default function ArtifactLibraryWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Artifacts"

description="Manage governed artifacts, ownership, versions, and relationships."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
artifactLibraryPreview.map(
item=>({

id:item.id,

name:item.name,

status:item.ownership,

})
)
}

columns={[

{
field:"name",
label:"Artifact",
},

{
field:"status",
label:"Ownership",
},

]}

onSelect={()=>{}}

/>

</Stack>

</EnterpriseWorkspaceLayout>

)

}
