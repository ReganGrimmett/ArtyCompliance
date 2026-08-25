import {
    Stack,
} from "@mui/material"


import EnterpriseDashboardOverview from "./EnterpriseDashboardOverview"

import DashboardWorkspaceEntryCards from "./DashboardWorkspaceEntryCards"


export default function EnterpriseDashboardShell(){

return (

<Stack spacing={3}>

<EnterpriseDashboardOverview />

<DashboardWorkspaceEntryCards />

</Stack>

)

}
