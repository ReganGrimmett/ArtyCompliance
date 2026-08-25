import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import {
organizationDashboardWidgets,
providerDashboardWidgets,
} from "../../models/dashboardWorkspaceModel"

import {
useWorkspaceBoundary,
} from "../../../shared/enterprise/hooks/useWorkspaceBoundary"

import {
canRenderDashboardWidget,
} from "../../workspace/dashboardWidgetResolver"


export default function DashboardWorkspaceExperience(){

const workspaceBoundary = useWorkspaceBoundary()

const widgets =
workspaceBoundary.workspaceType === "provider"
?
providerDashboardWidgets
:
organizationDashboardWidgets

const visibleWidgets =
widgets.filter(
widget =>
canRenderDashboardWidget(
widget.id,
workspaceBoundary.workspaceType ?? "organization",
workspaceBoundary.permissions ?? []
)
)


return (

<EnterpriseWorkspaceLayout

title="Dashboard"

description="Workspace-scoped compliance operations overview."

>

<Stack spacing={2.5}>


<Stack
direction="row"
spacing={2}
sx={{
flexWrap:"wrap",
}}

>

{
visibleWidgets.map(
widget=>(

<Card
key={widget.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{widget.title}

</Typography>


<Typography
variant="h5"
>

{widget.value}

</Typography>


<Typography
color="text.secondary"
>

{widget.scope}

</Typography>


</CardContent>

</Card>

)
)
}

</Stack>


</Stack>

</EnterpriseWorkspaceLayout>

)

}
