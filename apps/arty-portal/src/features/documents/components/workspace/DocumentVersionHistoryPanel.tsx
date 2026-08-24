import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentVersionHistoryPanel(){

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
     Historical versions and change records.
    </Typography>


   </CardContent>

  </Card>

 )

}
