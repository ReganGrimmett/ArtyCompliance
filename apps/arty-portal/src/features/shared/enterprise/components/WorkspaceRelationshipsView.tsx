import {
Stack,
Typography,
} from "@mui/material"

import type {
WorkspaceRelationship,
} from "../models/workspaceRelationshipModel"


export default function WorkspaceRelationshipsView(
props:{
relationships:WorkspaceRelationship[]
}
){

return (

<Stack spacing={1}>

{
props.relationships.map(
relationship=>(

<Typography
key={relationship.id}
variant="body2"
>
{relationship.label}
</Typography>

)
)
}

</Stack>

)

}
