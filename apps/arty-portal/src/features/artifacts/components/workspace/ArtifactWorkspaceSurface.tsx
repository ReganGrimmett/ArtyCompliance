import {
  Stack,
} from "@mui/material"


type Props = {

  inventory:React.ReactNode

  detail:React.ReactNode

}


export default function ArtifactWorkspaceSurface(
props:Props,
){

return (

<Stack
  direction={{
    xs:"column",
    lg:"row",
  }}
  spacing={3}
>

  <Stack
    sx={{
      flex:1,
    }}
  >

    {props.inventory}

  </Stack>


  <Stack
    sx={{
      flex:1,
    }}
  >

    {props.detail}

  </Stack>


</Stack>

)

}
