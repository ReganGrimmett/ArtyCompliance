import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FrameworkWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{fontWeight:700}}
    >
     Framework Workspace
    </Typography>

    <Typography color="text.secondary">
     Framework hierarchy, versions, and relationships.
    </Typography>

   </CardContent>

  </Card>

 )

}
