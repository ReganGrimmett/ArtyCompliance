import {
CircularProgress,
Stack,
} from "@mui/material"


export default function WorkspaceLoadingState(){

return (

<Stack
sx={{
alignItems:"center",
padding:3,
}}
>

<CircularProgress />

</Stack>

)

}
