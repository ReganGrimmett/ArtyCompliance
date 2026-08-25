import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function SSPWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{fontWeight:700}}
    >
     SSP Workspace
    </Typography>

    <Typography color="text.secondary">
     Security plan sections, editing, versions, and relationships.
    </Typography>

   </CardContent>

  </Card>

 )

}
