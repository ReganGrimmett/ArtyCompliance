import {
Stack,
Typography,
} from "@mui/material"

import type {
WorkspaceCapability,
} from "../models/workspaceCapabilityModel"


export default function WorkspaceCapabilitySummary(
props:{
capability?:WorkspaceCapability
}
){

if(!props.capability){

return null

}


return (

<Stack spacing={0.5}>

<Typography
variant="subtitle2"
>
{props.capability.displayName}
</Typography>

<Typography
variant="body2"
color="text.secondary"
>
Ownership: {props.capability.ownership}
</Typography>

<Typography
variant="body2"
color="text.secondary"
>
Features: {props.capability.features.join(", ")}
</Typography>

</Stack>

)

}
