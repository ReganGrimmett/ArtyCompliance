import {
Stack,
Button,
} from "@mui/material"


const sections=[

"Overview",

"Requirements",

"Evidence",

"Documents",

"SSP",

"Findings",

"QA",

"Closure",

]


export default function AssessmentSectionNavigation(){

return (

<Stack spacing={1}>

{
sections.map(
section=>(

<Button
key={section}
variant="outlined"
size="small"
>

{section}

</Button>

)
)
}

</Stack>

)

}
