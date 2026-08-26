import type {
  ReactNode,
} from "react"

import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  title:string
  value?:ReactNode
  description?:ReactNode
  children?:ReactNode
}


export default function AssessmentHomeCard({
  title,
  value,
  description,
  children,
}:Props){
  return (
    <Card
      variant="outlined"
      sx={{
        height:"100%",
        minWidth:0,
      }}
    >
      <CardContent
        sx={{
          height:"100%",
        }}
      >
        <Stack
          spacing={1.25}
          sx={{
            height:"100%",
          }}
        >
          <Typography
            variant="overline"
            color="text.secondary"
            sx={{
              fontWeight:700,
              letterSpacing:0.8,
              lineHeight:1.4,
            }}
          >
            {title}
          </Typography>

          {
            value !== undefined && (
              <Typography
                variant="h5"
                sx={{
                  fontWeight:700,
                  overflowWrap:"anywhere",
                }}
              >
                {value}
              </Typography>
            )
          }

          {
            description && (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                {description}
              </Typography>
            )
          }

          {children}
        </Stack>
      </CardContent>
    </Card>
  )
}
