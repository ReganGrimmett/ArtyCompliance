import {
Stack,
Typography,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
relationshipWorkspacePreview,
} from "../models/relationshipWorkspaceModel"


export default function RelationshipWorkspaceExperience(
props:{
title:string
description:string
}
){

return (

<EnterpriseWorkspaceLayout
title={props.title}
description={props.description}
>

<Stack spacing={2}>

<Typography
variant="h6"
>
Relationship Management
</Typography>


<InteractiveWorkspaceTable

rows={
relationshipWorkspacePreview.map(
item=>({

id:item.id,

name:item.name,

status:item.status,

})
)
}

columns={[
{
field:"name",
label:"Name",
},
{
field:"status",
label:"Status",
},
]}

onSelect={()=>{}}

/>


</Stack>

</EnterpriseWorkspaceLayout>

)

}
