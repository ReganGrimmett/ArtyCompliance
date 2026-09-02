import {
  Box,
  Paper,
  Stack,
  Typography,
} from "@mui/material"


type Props = {
  inventory:React.ReactNode
  detail:React.ReactNode
  toolbar?:React.ReactNode
}


export default function ArtifactWorkspaceShell(
  props:Props,
){

  return (

    <Stack
      spacing={2}
      sx={{
        width:"100%",
        minHeight:"70vh",
      }}
    >

      {
        props.toolbar && (
          <Box>
            {props.toolbar}
          </Box>
        )
      }


      <Box
        sx={{
          display:"grid",
          gridTemplateColumns:{
            xs:"1fr",
            lg:"360px minmax(0,1fr)",
          },
          gap:2,
          alignItems:"stretch",
        }}
      >

        <Paper
          elevation={0}
          sx={{
            p:2,
            border:1,
            borderColor:"divider",
            minHeight:500,
            overflow:"auto",
          }}
        >

          <Stack spacing={1.5}>

            <Typography variant="subtitle1">
              Artifact Library
            </Typography>

            {
              props.inventory
            }

          </Stack>

        </Paper>


        <Paper
          elevation={0}
          sx={{
            p:2,
            border:1,
            borderColor:"divider",
            minHeight:500,
          }}
        >

          {
            props.detail
          }

        </Paper>


      </Box>


    </Stack>

  )

}
