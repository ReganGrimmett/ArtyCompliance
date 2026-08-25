import {
    Box,
    Typography,
} from "@mui/material"


import type {
    DashboardAudience,
    DashboardWidgetConfiguration,
} from "../../configuration/dashboardWidgetConfiguration"


import {
    dashboardRegistry,
} from "../../models/dashboardRegistryModel"


interface Props {

    audience:
        DashboardAudience

    configuration:
        DashboardWidgetConfiguration[]

}


export default function DashboardWidgetRenderer({
    audience,
    configuration,
}:Props){

const widgets =
    configuration
        .filter(
            item =>
                item.visible &&
                item.audience === audience,
        )
        .sort(
            (a,b) =>
                a.order-b.order,
        )


return (

<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
md:"repeat(2,minmax(0,1fr))",
},
gap:2,
}}
>

{
widgets.map(
item => {

const widget =
    [
        ...dashboardRegistry.providerWidgets,
        ...dashboardRegistry.organizationWidgets,
    ]
    .find(
        candidate =>
            candidate.id === item.widgetId,
    )


return (

<Box
key={item.widgetId}
sx={{
gridColumn:
    item.width === "large"
        ? "span 2"
        : "span 1",
}}
>

<Typography
sx={{
fontWeight:700,
}}
>
{widget?.title ?? item.widgetId}
</Typography>

<Typography
color="text.secondary"
>
Dashboard widget content placeholder.
</Typography>

</Box>

)

},
)

}

</Box>

)

}
