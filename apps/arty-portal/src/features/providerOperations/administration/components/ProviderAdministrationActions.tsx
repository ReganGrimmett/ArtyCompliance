import {
Button,
Stack,
} from "@mui/material"

import WorkspaceActionGuard from "../../../shared/enterprise/components/WorkspaceActionGuard"

import {
providerAdministrationActions,
} from "../models/providerAdministrationActionModel"


export default function ProviderAdministrationActions(){

return (

<Stack
direction="row"
spacing={1}
>

{
providerAdministrationActions.map(
action => (

<WorkspaceActionGuard
key={action.id}
capability={action.requiredCapability}
>

<Button
variant={
action.id === "create-provider-user"
?
"contained"
:
"outlined"
}
>
{action.label}
</Button>

</WorkspaceActionGuard>

)
)

}

</Stack>

)

}
