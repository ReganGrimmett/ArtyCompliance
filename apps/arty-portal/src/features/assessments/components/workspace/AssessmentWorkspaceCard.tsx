import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"

import type {
  ReactNode,
} from "react"


interface Props {
  title: string
  children: ReactNode
}


export default function AssessmentWorkspaceCard({
  title,
  children,
}: Props) {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Typography
          variant="subtitle1"
          sx={{
            fontWeight: 700,
            mb: 2,
          }}
        >
          {title}
        </Typography>


        {children}


      </CardContent>

    </Card>
  )
}
