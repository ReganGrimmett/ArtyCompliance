import {
Card,
CardContent,
Divider,
Stack,
Typography,
Chip,
} from "@mui/material"


const traceabilityItems = [

{
label:"Assessments",
value:"3 linked",
},

{
label:"Requirements",
value:"12 linked",
},

{
label:"Objectives",
value:"28 linked",
},

{
label:"Evidence Packages",
value:"5 linked",
},

{
label:"Findings",
value:"1 linked",
},

]


export default function ArtifactTraceabilityPanel(){

return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>

<Typography
sx={{fontWeight:700}}
>
Artifact Traceability
</Typography>


<Typography color="text.secondary">
Connected compliance objects and governance relationships.
</Typography>


<Divider />


{
traceabilityItems.map(
item=>(

<Stack
key={item.label}
direction="row"
sx={{
justifyContent:"space-between",
alignItems:"center",
}}
>

<Typography>
{item.label}
</Typography>


<Chip
label={item.value}
variant="outlined"
/>


</Stack>

)

)

}


</Stack>

</CardContent>

</Card>

)

}

