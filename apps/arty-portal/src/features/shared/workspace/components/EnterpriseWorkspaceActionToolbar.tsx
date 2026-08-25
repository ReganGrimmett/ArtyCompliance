import {
 Stack,
 Button,
} from "@mui/material"


interface Props {

 actions:string[]

}


export default function EnterpriseWorkspaceActionToolbar({
 actions,
}:Props){

 return (

  <Stack
   direction="row"
   spacing={1}
   sx={{
    flexWrap:"wrap",
   }}
  >

   {
    actions.map(
     action => (

      <Button
       key={action}
       variant="outlined"
      >
       {action}
      </Button>

     )
    )
   }

  </Stack>

 )

}
