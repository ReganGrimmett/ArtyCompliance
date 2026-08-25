import {
CircularProgress,
Stack,
Typography,
} from "@mui/material"


export default function WorkspaceLoadingState(){

return (

<Stack
sx={{
gap:2,
alignItems:"center",
}}
>

<CircularProgress />

<Typography>

Loading workspace...

</Typography>

</Stack>

)

}
