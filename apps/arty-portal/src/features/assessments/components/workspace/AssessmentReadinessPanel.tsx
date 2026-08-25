import {
Stack,
Typography,
} from "@mui/material"


import {
assessmentReadinessPreview,
} from "../../models/assessmentReadinessModel"


export default function AssessmentReadinessPanel(){

return (

<Stack spacing={1}>

{
assessmentReadinessPreview.map(
item=>(

<Typography
key={item.id}
>

{item.label}: {item.status}

</Typography>

)
)
}

</Stack>

)

}
