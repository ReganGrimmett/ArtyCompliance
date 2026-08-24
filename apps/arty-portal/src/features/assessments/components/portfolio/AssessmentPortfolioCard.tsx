import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"

import type {
  AssessmentPortfolioRow,
} from "../../models/assessmentPortfolioModel"


interface Props {
 assessment: AssessmentPortfolioRow
}


export default function AssessmentPortfolioCard({
 assessment,
}:Props){

 return (
  <Card>
   <CardContent>

    <Typography variant="h6">
      {assessment.name}
    </Typography>

    <Typography color="text.secondary">
      {assessment.organizationName}
    </Typography>

    <Typography>
      Lifecycle: {assessment.lifecycleStatus}
    </Typography>

    <Typography>
      Progress: {assessment.progress}%
    </Typography>

   </CardContent>
  </Card>
 )
}
