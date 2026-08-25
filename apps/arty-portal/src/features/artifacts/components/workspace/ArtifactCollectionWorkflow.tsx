import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactCollectionWorkflow(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Collection Workflow
    </Typography>


    <Typography color="text.secondary">
     Requests, assignments, collection, review, and acceptance.
    </Typography>


   </CardContent>

  </Card>

 )

}
