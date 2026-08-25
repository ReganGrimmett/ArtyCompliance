import {
    Button,
    Card,
    CardContent,
    Stack,
    Typography,
} from "@mui/material"


import {
    dashboardLaunchConfigurations,
} from "../routing/dashboardWorkspaceLaunchModel"


export default function DashboardWorkspaceEntryCards(){

return (

<Stack spacing={2}>

{
dashboardLaunchConfigurations.map(
entry=>(

<Card
key={entry.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>
{entry.title}
</Typography>


<Typography
color="text.secondary"
>
{entry.description}
</Typography>


<Button
variant="outlined"
href={entry.route}
sx={{
mt:1,
}}
>
Open Workspace
</Button>


</CardContent>

</Card>

),
)

}

</Stack>

)

}
