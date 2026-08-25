import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactVersionHistoryPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Version History
    </Typography>


    <Typography
     color="text.secondary"
    >
     Historical artifact versions and change records.
    </Typography>


   </CardContent>

  </Card>

 )

}
