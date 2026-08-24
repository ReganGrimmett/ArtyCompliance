import {
  Chip,
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  sections: {
    title: string
    status: string
  }[]
}


export default function AssessmentSSPSectionStatus({
  sections,
}: Props) {

  return (
    <Stack spacing={1}>

      <Typography
        variant="subtitle2"
        sx={{
          fontWeight: 700,
        }}
      >
        SSP Section Status
      </Typography>


      {
        sections.map(section => (
          <Stack
            key={section.title}
            direction="row"
            spacing={1}
            sx={{
              alignItems: "center",
            }}
          >

            <Typography
              variant="body2"
              sx={{
                flex: 1,
              }}
            >
              {section.title}
            </Typography>


            <Chip
              size="small"
              label={section.status}
            />

          </Stack>
        ))
      }


    </Stack>
  )
}
