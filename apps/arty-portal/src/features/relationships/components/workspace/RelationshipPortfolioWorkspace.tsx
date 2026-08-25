import {
Stack,
Typography,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import type {
RelationshipWorkspaceRecord,
} from "../../models/organizationProviderWorkspaceModel"


export default function RelationshipPortfolioWorkspace(
props:{
title:string
description:string
records:RelationshipWorkspaceRecord[]
}
){

return (

<EnterpriseWorkspaceLayout

title={props.title}

description={props.description}

>

<Stack spacing={2}>

<WorkspaceSearchToolbar

search=""

onSearch={()=>{}}

/>


<Typography
variant="h6"
>
Relationship Portfolio
</Typography>


<InteractiveWorkspaceTable

rows={
props.records.map(
record=>({

id:record.id,

name:record.name,

status:record.status,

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
