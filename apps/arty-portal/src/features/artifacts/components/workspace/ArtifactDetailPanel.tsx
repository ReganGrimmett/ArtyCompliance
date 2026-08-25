import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactDetailPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Artifact Details
    </Typography>


    <Typography
     color="text.secondary"
    >
     Metadata, ownership, applicability, and assessment usage.
    </Typography>

   </CardContent>

  </Card>

 )

}
