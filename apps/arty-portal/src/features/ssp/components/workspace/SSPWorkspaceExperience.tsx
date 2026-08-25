import {
Stack,
Typography,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import {
sspSections,
} from "../../models/sspWorkspaceModel"


export default function SSPWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="SSP"

description="Manage System Security Plan content, sections, and history."

>

<Stack spacing={2}>

{
sspSections.map(
section=>(

<Typography
key={section.id}
>

{section.title} 
({section.status})

</Typography>

)
)
}

</Stack>

</EnterpriseWorkspaceLayout>

)

}
